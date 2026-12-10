using System;
using System.Collections.Generic;

namespace NightRun.Rules
{







    public static class Loc
    {

        public static Func<string, object[], string> Lookup;

        public static string T(string key, params object[] args)
        {
            if (Lookup == null) return key;
            object[] a = args ?? new object[0];
            return OnePeriod(Lookup(key, a), a);
        }





        private static string OnePeriod(string text, object[] args)
        {
            if (text == null) return null;
            foreach (object o in args)
            {
                var s = o as string;
                if (string.IsNullOrEmpty(s) || (s[s.Length - 1] != '。' && s[s.Length - 1] != '.')) continue;
                text = text.Replace(s + "。", s).Replace(s + ".", s);
            }
            return text;
        }






        public static Func<bool> OneFormsAvailable;






        public static string TN(string key, long n, params object[] args)
        {
            if (n == 1 && (OneFormsAvailable == null || OneFormsAvailable()))
            {
                string one = key + "_one";
                string s = T(one, args);
                if (s != one) return s;
            }
            return T(key, args);
        }


        public static void UseTable(Dictionary<string, string> table)
        {
            Lookup = (key, args) =>
            {
                string v;
                if (!table.TryGetValue(key, out v)) return key;
                if (args == null || args.Length == 0) return v;
                try { return string.Format(v, args); }
                catch (FormatException) { return v; }
            };
        }






        public static Dictionary<string, string> ParseCsv(string text)
        {
            var d = new Dictionary<string, string>();
            if (text == null) return d;
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#")) continue;
                int comma = line.IndexOf(',');
                if (comma < 0) continue;
                string key = line.Substring(0, comma).Trim();
                if (key.Length == 0) continue;
                d[key] = ParseValue(line.Substring(comma + 1));
            }
            return d;
        }

        private static string ParseValue(string raw)
        {
            string s = raw.Trim();
            if (s.Length >= 2 && s.StartsWith("\"") && s.EndsWith("\"")) s = s.Substring(1, s.Length - 2).Replace("\"\"", "\"");
            return s.Replace("\\n", "\n");
        }
    }
}
