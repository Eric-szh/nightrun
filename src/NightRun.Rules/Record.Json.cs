using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NightRun.Rules
{







    public static class RecJson
    {
        public static object Parse(string s)
        {
            if (s == null) throw new FormatException("空的 JSON");
            int i = 0;
            object v = Value(s, ref i);
            Skip(s, ref i);
            if (i < s.Length) throw new FormatException("JSON 末尾多了东西（第 " + i + " 个字符）");
            return v;
        }

        private static void Skip(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\r' || s[i] == '\n' || s[i] == '﻿')) i++;
        }

        private static object Value(string s, ref int i)
        {
            Skip(s, ref i);
            if (i >= s.Length) throw new FormatException("JSON 提前结束");
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>();
                i++;
                Skip(s, ref i);
                if (i < s.Length && s[i] == '}') { i++; return d; }
                while (true)
                {
                    Skip(s, ref i);
                    if (i >= s.Length || s[i] != '"') throw new FormatException("JSON 对象的键要用引号（第 " + i + " 个字符）");
                    string k = Str(s, ref i);
                    Skip(s, ref i);
                    if (i >= s.Length || s[i] != ':') throw new FormatException("JSON 少了冒号（第 " + i + " 个字符）");
                    i++;
                    d[k] = Value(s, ref i);
                    Skip(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == '}') { i++; return d; }
                    throw new FormatException("JSON 对象没收尾（第 " + i + " 个字符）");
                }
            }
            if (c == '[')
            {
                var l = new List<object>();
                i++;
                Skip(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value(s, ref i));
                    Skip(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == ']') { i++; return l; }
                    throw new FormatException("JSON 数组没收尾（第 " + i + " 个字符）");
                }
            }
            if (c == '"') return Str(s, ref i);
            if (Word(s, ref i, "true")) return true;
            if (Word(s, ref i, "false")) return false;
            if (Word(s, ref i, "null")) return null;
            int start = i;
            bool frac = false;
            if (i < s.Length && (s[i] == '-' || s[i] == '+')) i++;
            while (i < s.Length && ((s[i] >= '0' && s[i] <= '9') || s[i] == '.' || s[i] == 'e' || s[i] == 'E' || s[i] == '-' || s[i] == '+'))
            {
                if (s[i] == '.' || s[i] == 'e' || s[i] == 'E') frac = true;
                i++;
            }
            if (i == start) throw new FormatException("JSON 里有不认识的字符（第 " + i + " 个字符）");
            string num = s.Substring(start, i - start);
            if (!frac)
            {
                long n;
                if (long.TryParse(num, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n)) return n;
            }
            double dv;
            if (double.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out dv)) return dv;
            throw new FormatException("JSON 里的数读不出来：" + num);
        }

        private static bool Word(string s, ref int i, string w)
        {
            if (string.CompareOrdinal(s, i, w, 0, w.Length) != 0) return false;
            i += w.Length;
            return true;
        }

        private static string Str(string s, ref int i)
        {
            i++;
            var sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (i >= s.Length) break;
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        if (i + 4 > s.Length) throw new FormatException("JSON 的 \\u 不完整");
                        sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default: sb.Append(e); break;
                }
            }
            throw new FormatException("JSON 字符串没收尾");
        }


        public static void Quote(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }


        public static string Quote(string s)
        {
            var sb = new StringBuilder();
            Quote(sb, s ?? "");
            return sb.ToString();
        }

        public static string Num(float f) { return f.ToString("0.####", CultureInfo.InvariantCulture); }


        public static void Write(StringBuilder sb, object v)
        {
            if (Scalar(sb, v)) return;
            var d = v as Dictionary<string, object>;
            if (d != null)
            {
                sb.Append('{');
                bool first = true;
                foreach (KeyValuePair<string, object> kv in d)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    Quote(sb, kv.Key);
                    sb.Append(':');
                    Write(sb, kv.Value);
                }
                sb.Append('}');
                return;
            }
            var l = v as List<object>;
            if (l != null)
            {
                sb.Append('[');
                for (int i = 0; i < l.Count; i++) { if (i > 0) sb.Append(','); Write(sb, l[i]); }
                sb.Append(']');
                return;
            }
            throw new FormatException("写不了这种值：" + v.GetType().Name);
        }


        private static bool Scalar(StringBuilder sb, object v)
        {
            if (v == null) { sb.Append("null"); return true; }
            if (v is string) { Quote(sb, (string)v); return true; }
            if (v is bool) { sb.Append((bool)v ? "true" : "false"); return true; }
            if (v is int || v is long || v is short || v is byte || v is uint || v is ulong || v is ushort)
            {
                sb.Append(Convert.ToString(v, CultureInfo.InvariantCulture));
                return true;
            }
            if (v is float) { float f = (float)v; sb.Append(float.IsNaN(f) || float.IsInfinity(f) ? "null" : f.ToString("R", CultureInfo.InvariantCulture)); return true; }
            if (v is double) { double d = (double)v; sb.Append(double.IsNaN(d) || double.IsInfinity(d) ? "null" : d.ToString("R", CultureInfo.InvariantCulture)); return true; }
            return false;
        }


        internal sealed class Raw
        {
            public readonly string Text;
            public Raw(string text) { Text = string.IsNullOrEmpty(text) ? "null" : text; }
        }






        public static string Pretty(object v)
        {
            var sb = new StringBuilder();
            PrettyValue(sb, v, 0);
            return sb.ToString();
        }

        private static void PrettyValue(StringBuilder sb, object v, int depth)
        {
            if (v is Raw) { sb.Append(((Raw)v).Text); return; }
            if (Scalar(sb, v)) return;
            var dict = v as IDictionary<string, object>;
            if (dict != null)
            {
                if (dict.Count == 0) { sb.Append("{}"); return; }
                sb.Append('{');
                bool first = true;
                foreach (KeyValuePair<string, object> kv in dict)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append('\n').Append(' ', depth + 1).Append(Quote(kv.Key)).Append(": ");
                    PrettyValue(sb, kv.Value, depth + 1);
                }
                sb.Append('\n').Append(' ', depth).Append('}');
                return;
            }
            var list = v as System.Collections.IEnumerable;
            if (list != null)
            {
                var items = new List<object>();
                foreach (object o in list) items.Add(o);
                if (items.Count == 0) { sb.Append("[]"); return; }
                bool flat = true;
                foreach (object o in items) if (o is System.Collections.IEnumerable && !(o is string)) { flat = false; break; }
                sb.Append('[');
                for (int i = 0; i < items.Count; i++)
                {
                    if (i > 0) sb.Append(flat ? ", " : ",");
                    if (!flat) sb.Append('\n').Append(' ', depth + 1);
                    PrettyValue(sb, items[i], depth + 1);
                }
                if (!flat) sb.Append('\n').Append(' ', depth);
                sb.Append(']');
                return;
            }
            sb.Append(Quote(v.ToString()));
        }


        public static ulong Hash(string s, ulong h = 1469598103934665603UL)
        {
            unchecked
            {
                for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 1099511628211UL; }
                return h;
            }
        }

        public static string Hex(ulong v) { return v.ToString("x16", CultureInfo.InvariantCulture); }


        public static Dictionary<string, object> Obj(object v) { var d = v as Dictionary<string, object>; if (d == null) throw new FormatException("这里应该是 JSON 对象"); return d; }
        public static List<object> Arr(object v) { var l = v as List<object>; if (l == null) throw new FormatException("这里应该是 JSON 数组"); return l; }
        public static object Get(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) ? v : null; }
        public static long Long(object v) { if (v is long) return (long)v; if (v is double) return (long)(double)v; if (v is string) return long.Parse((string)v, CultureInfo.InvariantCulture); if (v == null) return 0; throw new FormatException("这里应该是数"); }
        public static string Text(object v) { return v as string; }


        public static bool Real(object v, out double n)
        {
            n = v is long ? (long)v : v is double ? (double)v : 0;
            return v is long || v is double;
        }



        public static Dictionary<string, object> Obj(object o, string key)
        {
            return Get(o as Dictionary<string, object>, key) as Dictionary<string, object>;
        }

        public static List<object> Arr(object o, string key)
        {
            return Get(o as Dictionary<string, object>, key) as List<object>;
        }

        public static string GetStr(object o, string key, string fallback)
        {
            object v = Get(o as Dictionary<string, object>, key);
            if (v is string) return (string)v;
            return v is long || v is double ? Convert.ToString(v, CultureInfo.InvariantCulture) : fallback;
        }

        public static int GetInt(object o, string key, int fallback)
        {
            object v = Get(o as Dictionary<string, object>, key);
            double x;
            if (Real(v, out x)) return (int)Math.Round(x);
            int n;
            return v is string && int.TryParse((string)v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : fallback;
        }

        public static float GetFloat(object o, string key, float fallback)
        {
            object v = Get(o as Dictionary<string, object>, key);
            double x;
            return Real(v, out x) ? (float)x : fallback;
        }

        public static bool GetBool(object o, string key, bool fallback)
        {
            object v = Get(o as Dictionary<string, object>, key);
            return v is bool ? (bool)v : fallback;
        }


        public static bool Pair(object o, out float x, out float y)
        {
            x = y = 0f;
            var l = o as List<object>;
            double a, b;
            if (l == null || l.Count < 2 || !Real(l[0], out a) || !Real(l[1], out b)) return false;
            x = (float)a;
            y = (float)b;
            return true;
        }
    }
}
