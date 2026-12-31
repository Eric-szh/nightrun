using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    public abstract class AuthorField
    {
        public string Name, Zh, En;

        public string To = "";

        public bool Must;

        public bool Key;

        public bool Untold;

        public bool OwnOnly;

        internal string Gate;
    }


    public sealed class AuthorField<D> : AuthorField
    {

        internal Func<D, object, string, string> Read;
    }





    public class FieldTable<D>
    {
        public readonly AuthorField<D>[] Fields;

        internal bool Colon;
        private readonly Dictionary<string, AuthorField<D>> _byName = new Dictionary<string, AuthorField<D>>(StringComparer.Ordinal);

        internal FieldTable(params AuthorField<D>[] fields)
        {
            Fields = fields;
            foreach (AuthorField<D> f in fields) _byName.Add(f.Name, f);
        }

        public AuthorField<D> Of(string name) { AuthorField<D> f; return _byName.TryGetValue(name, out f) ? f : null; }


        protected virtual string Hint(string name) { return ""; }


        internal bool Read(D into, Row row, FieldLog log, string path = "")
        {
            foreach (KeyValuePair<string, object> kv in row) if (Of(kv.Key) == null) log.Note(log.Unknown(path + kv.Key, kv.Value) + Hint(kv.Key));
            bool ok = true;
            foreach (AuthorField<D> f in Fields)
            {
                object v;
                bool wrote = row.TryGetValue(f.Name, out v), refuse = f.Key || log.Strict;
                string line;
                if (f.OwnOnly && log.Source != GunRegistry.BuiltInSource) { if (wrote) log.Note(path + f.Name + "：这一栏只有长夜自己写，不看它"); continue; }
                if (wrote && !Trials.Open(Trials.Rows, f.Gate ?? f.Name, log.Source)) line = Trials.Why(f.Name) + (refuse ? log.Refused : log.Dropped);
                else
                {
                    wrote &= v != null || log.Nulls;
                    string why = wrote ? f.Read(into, v, path + f.Name) : !f.Must ? null : log.Missing ?? f.Read(into, null, path + f.Name);
                    if (why == null) continue;
                    line = log.Wrong(path + f.Name, why, v, refuse);
                }
                (refuse ? log.Bad : log.Note)(line);
                ok &= !refuse;
            }
            return ok;
        }


        internal Dictionary<string, string> Help()
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            Tell(d, "");
            return d;
        }


        internal void Tell(Dictionary<string, string> d, string pre)
        {
            string zh = Colon ? "必填：" : "（必填）", en = Colon ? "Required: " : "(required) ";
            foreach (AuthorField<D> f in Fields)
                if (!f.Untold && !f.OwnOnly && Trials.Open(Trials.Rows, f.Gate ?? f.Name, null)) d[pre + f.Name] = (f.Must ? zh : "") + f.Zh + " | " + (f.Must ? en : "") + f.En;
        }
    }


    internal sealed class FieldLog
    {

        internal string Source;

        internal Action<string> Bad, Note;

        internal string Missing;

        internal string Refused, Dropped;

        internal bool Strict;

        internal bool Nulls;

        internal Func<string, object, string> Unknown;

        internal Func<string, string, object, bool, string> Wrong;

        private FieldLog() { Wrong = (at, why, v, refuse) => at + "：" + why + (v != null && !why.Contains(Given) ? Got(v) : "") + (refuse ? Refused : Dropped); }


        internal static FieldLog Say(string source, string what)
        {
            Action<string> say = why => ModRegistry.Say(what, why);
            return new FieldLog { Source = source, Bad = say, Note = say, Missing = "没写", Refused = "，整条不收", Dropped = "，这一栏不算", Unknown = (at, v) => "没有 " + at + " 这一栏，不看它" };
        }


        internal static FieldLog Say(string source, string what, Func<string, string, object, bool, string> wrong)
        {
            FieldLog log = Say(source, what);
            log.Missing = null;
            log.Nulls = true;
            log.Wrong = wrong;
            return log;
        }


        internal static FieldLog List(string source, List<string> bad, List<string> notes, string dropped = "，这一栏不算")
        {
            return new FieldLog { Source = source, Bad = bad.Add, Note = notes.Add, Missing = "必填，没写", Refused = "", Dropped = dropped, Unknown = (at, v) => at + "：没有这一栏，不管它" };
        }


        internal static FieldLog Self(string source, Action<string> say, Func<string, object, string> unknown)
        {
            return new FieldLog { Source = source, Bad = say, Note = say, Nulls = true, Unknown = unknown };
        }


        internal void Drop(string at, string why) { Note(at + "：" + why + Dropped); }


        internal bool Int(string at, object v, int min, int max, Action<int> put)
        {
            string why = FieldRead.Int(v, min, max, put);
            if (why != null) Drop(at, why);
            return why == null;
        }

        private const string Given = "，给的是 ";
        internal static string Got(object v) { return Given + SiteFields.Show(v); }
    }


    internal static class FieldRows<D>
    {

        internal static AuthorField<D> Must(string name, string zh, string en, Func<D, object, string> read) { return Make(name, zh, en, (d, v, at) => read(d, v), true, true); }

        internal static AuthorField<D> Key(string name, string zh, string en, Func<D, object, string> read) { return Make(name, zh, en, (d, v, at) => read(d, v), false, true); }

        internal static AuthorField<D> Opt(string name, string zh, string en, Func<D, object, string> read) { return Make(name, zh, en, (d, v, at) => read(d, v), false, false); }


        internal static AuthorField<D> Must(string name, string zh, string en, Action<D, object, string> read) { return Make(name, zh, en, Quiet(read), true, true); }
        internal static AuthorField<D> Opt(string name, string zh, string en, Action<D, object, string> read) { return Make(name, zh, en, Quiet(read), false, false); }


        internal static AuthorField<D> Told(string name, string zh, string en, Func<object, Action<string>, object> read, Action<D, object, string> say, Action<D, object> put)
        {
            return Opt(name, zh, en, (d, v, at) =>
            {
                object got = read(v, why => say(d, v, why));
                if (got != null) put(d, got);
            });
        }


        internal static AuthorField<D> Flag(string name, string zh, string en, Action<D, bool> put)
        {
            return Opt(name, zh, en, (d, v) => { if (!(v is bool)) return "要 true 或 false"; put(d, (bool)v); return null; });
        }


        internal static AuthorField<D> Fn<F>(string name, string zh, string en, string type, Action<D, F> put) where F : class
        {
            return Opt(name, zh, en, (d, v) => { var f = v as F; if (f == null) return "要一个 " + type; put(d, f); return null; });
        }


        internal static AuthorField<D> Kept(string name, string zh, string en, int lo, int hi, Func<D, string> what, Action<D, int> put)
        {
            return Make(name, zh, en, (d, v, at) =>
            {
                int? n = ModRegistry.Whole(v);
                if (n == null) return "要整数";
                put(d, ModRegistry.Keep(n.Value, lo, hi, at, why => ModRegistry.Say(what(d), why)));
                return null;
            }, false, false);
        }


        internal static AuthorField<D> Untold(AuthorField<D> f) { f.Untold = true; return f; }

        internal static AuthorField<D> Gated(string gate, AuthorField<D> f) { f.Gate = gate; return f; }

        internal static AuthorField<D> Ours(AuthorField<D> f) { f.OwnOnly = true; return f; }


        internal static AuthorField<D> Must(string name, string to, string zh, string en, Action<D, object, string> read) { return For(to, Must(name, zh, en, read)); }
        internal static AuthorField<D> Opt(string name, string to, string zh, string en, Action<D, object, string> read) { return For(to, Opt(name, zh, en, read)); }
        internal static AuthorField<D> Flag(string name, string to, string zh, string en, Action<D, bool> put) { return For(to, Flag(name, zh, en, put)); }

        private static AuthorField<D> For(string to, AuthorField<D> f) { f.To = to; return f; }
        private static Func<D, object, string, string> Quiet(Action<D, object, string> read) { return (d, v, at) => { read(d, v, at); return null; }; }
        private static AuthorField<D> Make(string name, string zh, string en, Func<D, object, string, string> read, bool must, bool key) { return new AuthorField<D> { Name = name, Zh = zh, En = en, Read = read, Must = must, Key = key }; }
    }


    internal static class FieldRead
    {

        internal const string Act = "Action<Dictionary<string, object>>", AskRow = "Func<Dictionary<string, object>, Dictionary<string, object>>", AskAny = "Func<Dictionary<string, object>, object>";

        internal const string OrAsk = "，或一个 " + AskAny;


        internal static string Text(object v, Action<string> put, bool blank = true)
        {
            var s = v as string;
            if (string.IsNullOrEmpty(s) || !blank && s.Trim().Length == 0) return "要一个不空的字符串";
            put(s);
            return null;
        }


        internal static string Texts(object v, Action<string[]> put)
        {
            var all = v is string ? null : v as System.Collections.IEnumerable;
            var list = new List<string>();
            if (all != null) foreach (object o in all) { if (!(o is string)) { all = null; break; } list.Add((string)o); }
            if (all == null) return "要一串字符串";
            put(list.ToArray());
            return null;
        }


        internal static string Pick<T>(object v, string[] names, T[] values, Action<T> put)
        {
            int i = v is string ? Array.IndexOf(names, (string)v) : -1;
            if (i < 0) return "只收 " + string.Join("、", names);
            put(values[i]);
            return null;
        }


        internal static string[] Names(object v)
        {
            var one = v as string;
            var mixed = v as object[];
            var many = one != null ? new[] { one } : v as string[] ?? (mixed != null && Array.TrueForAll(mixed, x => x is string) ? Array.ConvertAll(mixed, x => (string)x) : null);
            return many == null || many.Length == 0 || Array.Exists(many, string.IsNullOrEmpty) ? null : many;
        }


        internal static string Picks<T>(object v, string[] names, T[] values, Action<T> put)
        {
            string[] all = Names(v);
            if (all == null || !Array.TrueForAll(all, s => Array.IndexOf(names, s) >= 0)) return "只收 " + string.Join("、", names);
            foreach (string s in all) put(values[Array.IndexOf(names, s)]);
            return null;
        }


        internal static string Int(object v, int min, int max, Action<int> put)
        {
            if (!(v is int) && !(v is long)) return "要整数" + FieldLog.Got(v);
            long n = v is int ? (int)v : (long)v;
            if (n < min || n > max) return (max == int.MaxValue ? n < min ? "至少 " + min : "太大" : "要 " + min + " 到 " + max) + "，给的是 " + n;
            put((int)n);
            return null;
        }


        internal static string Num(object v, RulesConfig c, int min, int max, Action<SiteNum, int> put)
        {
            string key = SiteNum.ConfigKey(v as string);
            if (key == null) return Int(v, min, max, x => put(x, x));
            int? now = SiteNum.Whole(ConfigKeys.Get(c ?? GunApi.ConfigNow, key));
            return now == null ? "配置里没有叫 " + key + " 的数" : Int(now.Value, min, max, x => put(SiteNum.Named(key), x));
        }


        internal static string Nums(object v, Action<SiteNum[]> put)
        {
            var list = new List<SiteNum>();
            foreach (object o in (v is string ? null : v as System.Collections.IEnumerable) ?? new[] { v })
            {
                string why = Num(o, null, int.MinValue, int.MaxValue, (x, now) => list.Add(x));
                if (why != null) return why;
            }
            put(list.ToArray());
            return null;
        }


        internal static string Value(string field, object v, Func<object, object> read, bool only, string want, Action<AllyValue> put)
        {
            var x = new AllyValue(field, v, read);
            if (only ? !x.Asks : x.Bad) return want;
            put(x);
            return null;
        }


        internal static string Number(string field, object v, int min, int max, Action<AllyValue> put)
        {
            return Value(field, v, x => { int? n = ModRegistry.Whole(x); return n >= min && n <= max ? (object)n.Value : null; }, false, "要整数，" + min + " 到 " + max + OrAsk, put);
        }
    }
}
