using System;
using System.Collections;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public abstract class TalkDef
    {
        public readonly string Source;

        public AllyText Who { get; private set; }

        public string Look { get; private set; }

        public AllyText[] Lines { get; private set; }


        internal abstract Action<Dictionary<string, object>>[] Acts { get; }


        internal SitePerson Person;

        public int? With { get; internal set; }

        protected TalkDef(string source) { Source = source; }
        protected TalkDef(TalkDef same) : this(same.Source) { Who = same.Who; Look = same.Look; Lines = same.Lines; }


        protected string ReadHead(Dictionary<string, object> a)
        {
            object v;
            if (a.TryGetValue("who", out v) && v != null && (Who = AllyFields.Line(v)) == null) return "who 要字表键，或 [字表键, 数…]";
            if (a.TryGetValue("look", out v) && v != null && string.IsNullOrEmpty(Look = v as string)) return "look 要一张图的名字";
            if (!a.TryGetValue("lines", out v) || v == null || (Lines = ReadLines(v)) == null) return "lines 要一句或几句话的字表键，带数的写 [字表键, 数…]";
            return null;
        }





        protected static List<object> Many(Dictionary<string, object> a, string key, out string why)
        {
            object v;
            why = null;
            var l = new List<object>();
            if (!a.TryGetValue(key, out v) || v == null) return l;
            var many = v as IEnumerable;
            if (many == null || v is string || v is Dictionary<string, object>) { why = key + " 要一串"; return null; }
            try { foreach (object o in many) l.Add(o); }
            catch (Exception e) { why = key + " 翻到一半出错：" + e; return null; }
            return l;
        }


        private static AllyText[] ReadLines(object v)
        {
            object[] many = AllyFields.Many(v);
            object[] all = many == null || many.Length > 0 && !(many is string[]) && !(many is object[][]) && Array.FindLastIndex(many, x => ModRegistry.Whole(x) == null) == 0 ? new[] { v } : many;
            AllyText[] l = Array.ConvertAll(all, AllyFields.Line);
            return l.Length == 0 || Array.IndexOf(l, null) >= 0 ? null : l;
        }
    }
}
