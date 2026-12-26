using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NightRun.Rules
{







    public abstract class RecVisitor
    {
        public abstract bool Reading { get; }


        internal PowderedState.Keys Powder;

        public abstract long L(string k, long v);
        public abstract bool B(string k, bool v);
        public abstract string S(string k, string v);
        public abstract double D(string k, double v);
        public int I(string k, int v) { return (int)L(k, v); }

        public ulong U(string k, ulong v)
        {
            if (!Reading) { S(k, v == 0 ? null : v.ToString(CultureInfo.InvariantCulture)); return v; }
            string s = S(k, null);
            return s == null ? 0UL : ulong.Parse(s, CultureInfo.InvariantCulture);
        }



        protected internal abstract bool BeginObj(string k, bool isNull);
        protected internal abstract void EndObj();

        protected internal abstract int BeginArr(string k, int count, bool isNull);
        protected internal abstract void EndArr();

        protected internal abstract bool NullElem(bool isNull);


        public Pos P(string k, Pos v)
        {
            if (!Reading)
            {
                if (k != null && v.X == 0 && v.Y == 0) return v;
                BeginArr(k, 2, false); L(null, v.X); L(null, v.Y); EndArr();
                return v;
            }
            int n = BeginArr(k, 0, false);
            if (n < 0) return default(Pos);
            if (n != 2) throw new FormatException("坐标要两个数：" + k);
            var p = new Pos((int)L(null, 0), (int)L(null, 0));
            EndArr();
            return p;
        }


        public T O<T>(string k, T cur, Action<RecVisitor, T> body) where T : class, new()
        {
            if (!Reading)
            {
                if (!BeginObj(k, cur == null)) return cur;
                body(this, cur);
                EndObj();
                return cur;
            }
            if (!BeginObj(k, false)) return null;
            if (cur == null) cur = new T();
            body(this, cur);
            EndObj();
            return cur;
        }


        public T V<T>(string k, T cur, Func<RecVisitor, T, T> body) where T : struct
        {
            if (!Reading)
            {
                BeginObj(k, false);
                body(this, cur);
                EndObj();
                return cur;
            }
            if (!BeginObj(k, false)) return default(T);
            T r = body(this, default(T));
            EndObj();
            return r;
        }

        public int[] IA(string k, int[] cur)
        {
            if (!Reading)
            {
                if (cur == null) { BeginArr(k, 0, true); return null; }
                BeginArr(k, cur.Length, false);
                foreach (int x in cur) L(null, x);
                EndArr();
                return cur;
            }
            int n = BeginArr(k, 0, false);
            if (n < 0) return null;
            var a = new int[n];
            for (int i = 0; i < n; i++) a[i] = (int)L(null, 0);
            EndArr();
            return a;
        }

        public string[] SA(string k, string[] cur)
        {
            if (!Reading)
            {
                if (cur == null) { BeginArr(k, 0, true); return null; }
                BeginArr(k, cur.Length, false);
                foreach (string x in cur) { if (x == null) NullElem(true); else S(null, x); }
                EndArr();
                return cur;
            }
            int n = BeginArr(k, 0, false);
            if (n < 0) return null;
            var a = new string[n];
            for (int i = 0; i < n; i++) a[i] = NullElem(false) ? null : S(null, null);
            EndArr();
            return a;
        }

        public bool[] BA(string k, bool[] cur)
        {
            if (!Reading)
            {
                if (cur == null) { BeginArr(k, 0, true); return null; }
                BeginArr(k, cur.Length, false);
                foreach (bool x in cur) B(null, x);
                EndArr();
                return cur;
            }
            int n = BeginArr(k, 0, false);
            if (n < 0) return null;
            var a = new bool[n];
            for (int i = 0; i < n; i++) a[i] = B(null, false);
            EndArr();
            return a;
        }

        public Pos[] PA(string k, Pos[] cur)
        {
            if (!Reading)
            {
                if (cur == null) { BeginArr(k, 0, true); return null; }
                BeginArr(k, cur.Length, false);
                foreach (Pos x in cur) P(null, x);
                EndArr();
                return cur;
            }
            int n = BeginArr(k, 0, false);
            if (n < 0) return null;
            var a = new Pos[n];
            for (int i = 0; i < n; i++) a[i] = P(null, default(Pos));
            EndArr();
            return a;
        }


        public List<Pos> PL(string k, List<Pos> cur, bool inPlace = false)
        {
            if (Reading && !inPlace) cur = null;
            if (!Reading)
            {
                if (cur == null) { BeginArr(k, 0, true); return null; }
                BeginArr(k, cur.Count, false);
                foreach (Pos x in cur) P(null, x);
                EndArr();
                return cur;
            }
            int n = BeginArr(k, 0, false);
            if (n < 0) return null;
            List<Pos> l = cur ?? new List<Pos>(n);
            l.Clear();
            for (int i = 0; i < n; i++) l.Add(P(null, default(Pos)));
            EndArr();
            return l;
        }

        public List<int> ILst(string k, List<int> cur, bool inPlace = false)
        {
            if (Reading && !inPlace) cur = null;
            if (!Reading)
            {
                if (cur == null) { BeginArr(k, 0, true); return null; }
                BeginArr(k, cur.Count, false);
                foreach (int x in cur) L(null, x);
                EndArr();
                return cur;
            }
            int n = BeginArr(k, 0, false);
            if (n < 0) return null;
            List<int> l = cur ?? new List<int>(n);
            l.Clear();
            for (int i = 0; i < n; i++) l.Add((int)L(null, 0));
            EndArr();
            return l;
        }





        public HashSet<int> ISet(string k, HashSet<int> cur, bool inPlace = false, bool sorted = false)
        {
            if (Reading && !inPlace) cur = null;
            if (!Reading)
            {
                if (cur == null) { BeginArr(k, 0, true); return null; }
                BeginArr(k, cur.Count, false);
                IEnumerable<int> items = cur;
                if (sorted) { var l = new List<int>(cur); l.Sort(); items = l; }
                foreach (int x in items) L(null, x);
                EndArr();
                return cur;
            }
            int n = BeginArr(k, 0, false);
            if (n < 0) return null;
            HashSet<int> s = cur ?? new HashSet<int>();
            s.Clear();
            for (int i = 0; i < n; i++) s.Add((int)L(null, 0));
            EndArr();
            return s;
        }


        public Dictionary<int, int> IMap(string k, Dictionary<int, int> cur, bool inPlace = false)
        {
            if (Reading && !inPlace) cur = null;
            if (!Reading)
            {
                if (cur == null) { BeginArr(k, 0, true); return null; }
                BeginArr(k, cur.Count, false);
                foreach (KeyValuePair<int, int> kv in cur) { BeginArr(null, 2, false); L(null, kv.Key); L(null, kv.Value); EndArr(); }
                EndArr();
                return cur;
            }
            int n = BeginArr(k, 0, false);
            if (n < 0) return null;
            Dictionary<int, int> d = cur ?? new Dictionary<int, int>();
            d.Clear();
            for (int i = 0; i < n; i++)
            {
                if (BeginArr(null, 0, false) != 2) throw new FormatException("表的一项要两个数：" + k);
                int key = (int)L(null, 0);
                d[key] = (int)L(null, 0);
                EndArr();
            }
            EndArr();
            return d;
        }


        public List<T> LO<T>(string k, List<T> cur, Action<RecVisitor, T> body) where T : class, new()
        {
            if (!Reading)
            {
                if (cur == null) { BeginArr(k, 0, true); return null; }
                BeginArr(k, cur.Count, false);
                foreach (T x in cur) { if (x == null) NullElem(true); else { BeginObj(null, false); body(this, x); EndObj(); } }
                EndArr();
                return cur;
            }
            int n = BeginArr(k, 0, false);
            if (n < 0) return null;
            List<T> l = cur ?? new List<T>(n);
            for (int i = 0; i < n; i++)
            {
                T old = i < l.Count ? l[i] : null;
                T x = null;
                if (!NullElem(false))
                {
                    BeginObj(null, false);
                    x = old ?? new T();
                    body(this, x);
                    EndObj();
                }
                if (i < l.Count) l[i] = x; else l.Add(x);
            }
            if (l.Count > n) l.RemoveRange(n, l.Count - n);
            EndArr();
            return l;
        }





        public void States(string k, StateBag bag)
        {
            if (!Reading)
            {
                int n = 0;
                for (int i = 0; i < bag.Count; i++) if (!StateDefs.OldKeys(bag[i]) && !bag[i].Blank) n++;
                if (n == 0) return;
                BeginArr(k, n, false);
                for (int i = 0; i < bag.Count; i++)
                {
                    if (StateDefs.OldKeys(bag[i]) || bag[i].Blank) continue;
                    BeginObj(null, false); S("id", bag[i].Id); bag[i].Visit(this); EndObj();
                }
                EndArr();
                return;
            }
            bag.DropListed();
            int count = BeginArr(k, 0, false);
            if (count < 0) return;
            for (int i = 0; i < count; i++)
            {
                BeginObj(null, false);
                string id = S("id", null);
                int at = id == null ? -1 : StateDefs.IndexOf(id);
                if (string.IsNullOrEmpty(id)) throw new FormatException("记录里有一件状态没写 id");
                BattleState s = at < 0 ? new ModState(id) : StateDefs.All[at].New();
                s.Visit(this);
                EndObj();
                bag.Put(s);
            }
            EndArr();
        }

        public T[] AO<T>(string k, T[] cur, Action<RecVisitor, T> body) where T : class, new()
        {
            if (!Reading)
            {
                if (cur == null) { BeginArr(k, 0, true); return null; }
                BeginArr(k, cur.Length, false);
                foreach (T x in cur) { if (x == null) NullElem(true); else { BeginObj(null, false); body(this, x); EndObj(); } }
                EndArr();
                return cur;
            }
            int n = BeginArr(k, 0, false);
            if (n < 0) return null;
            T[] a = cur != null && cur.Length == n ? cur : new T[n];
            for (int i = 0; i < n; i++)
            {
                T old = ReferenceEquals(a, cur) ? a[i] : null;
                if (NullElem(false)) { a[i] = null; continue; }
                BeginObj(null, false);
                T x = old ?? new T();
                body(this, x);
                EndObj();
                a[i] = x;
            }
            EndArr();
            return a;
        }


        public List<T> LV<T>(string k, List<T> cur, Func<RecVisitor, T, T> body) where T : struct
        {
            if (Reading) cur = null;
            if (!Reading)
            {
                if (cur == null) { BeginArr(k, 0, true); return null; }
                BeginArr(k, cur.Count, false);
                foreach (T x in cur) { BeginObj(null, false); body(this, x); EndObj(); }
                EndArr();
                return cur;
            }
            int n = BeginArr(k, 0, false);
            if (n < 0) return null;
            List<T> l = cur ?? new List<T>(n);
            l.Clear();
            for (int i = 0; i < n; i++) { BeginObj(null, false); l.Add(body(this, default(T))); EndObj(); }
            EndArr();
            return l;
        }


        public int[][] IAA(string k, int[][] cur)
        {
            if (!Reading)
            {
                if (cur == null) { BeginArr(k, 0, true); return null; }
                BeginArr(k, cur.Length, false);
                foreach (int[] x in cur) { if (x == null) NullElem(true); else IA(null, x); }
                EndArr();
                return cur;
            }
            int n = BeginArr(k, 0, false);
            if (n < 0) return null;
            var a = new int[n][];
            for (int i = 0; i < n; i++) a[i] = NullElem(false) ? null : IA(null, null);
            EndArr();
            return a;
        }
    }


    public sealed class RecWriter : RecVisitor
    {
        private readonly StringBuilder _sb;
        private readonly Stack<bool> _first = new Stack<bool>();

        public RecWriter() : this(new StringBuilder()) { }
        public RecWriter(StringBuilder sb) { _sb = sb; }

        public override bool Reading { get { return false; } }
        public StringBuilder Builder { get { return _sb; } }
        public override string ToString() { return _sb.ToString(); }

        private void Key(string k)
        {
            if (_first.Count > 0)
            {
                if (!_first.Peek()) _sb.Append(',');
                _first.Pop(); _first.Push(false);
            }
            if (k != null) { RecJson.Quote(_sb, k); _sb.Append(':'); }
        }


        public void Open() { _sb.Append('{'); _first.Push(true); }
        public void Close() { _first.Pop(); _sb.Append('}'); }

        public void Raw(string k, string json) { if (json == null) return; Key(k); _sb.Append(json); }

        public override long L(string k, long v)
        {
            if (k != null && v == 0) return v;
            Key(k); _sb.Append(v.ToString(CultureInfo.InvariantCulture));
            return v;
        }
        public override bool B(string k, bool v)
        {
            if (k != null && !v) return v;
            Key(k); _sb.Append(v ? "true" : "false");
            return v;
        }
        public override string S(string k, string v)
        {
            if (v == null) { if (k == null) { Key(null); _sb.Append("null"); } return v; }
            Key(k); RecJson.Quote(_sb, v);
            return v;
        }
        public override double D(string k, double v)
        {
            if (k != null && v == 0) return v;
            Key(k); _sb.Append(v.ToString("R", CultureInfo.InvariantCulture));
            return v;
        }

        protected internal override bool BeginObj(string k, bool isNull)
        {
            if (isNull) { if (k == null) { Key(null); _sb.Append("null"); } return false; }
            Key(k); _sb.Append('{'); _first.Push(true);
            return true;
        }
        protected internal override void EndObj() { _first.Pop(); _sb.Append('}'); }
        protected internal override int BeginArr(string k, int count, bool isNull)
        {
            if (isNull) { if (k == null) { Key(null); _sb.Append("null"); } return -1; }
            Key(k); _sb.Append('['); _first.Push(true);
            return count;
        }
        protected internal override void EndArr() { _first.Pop(); _sb.Append(']'); }
        protected internal override bool NullElem(bool isNull) { if (isNull) { Key(null); _sb.Append("null"); } return isNull; }
    }


    public sealed class RecReader : RecVisitor
    {
        private sealed class Frame { public Dictionary<string, object> Obj; public List<object> Arr; public int Next; }
        private readonly Stack<Frame> _stack = new Stack<Frame>();

        public RecReader(Dictionary<string, object> root) { _stack.Push(new Frame { Obj = root }); }
        public static RecReader Of(string json) { return new RecReader(RecJson.Obj(RecJson.Parse(json))); }

        public override bool Reading { get { return true; } }

        private object Take(string k)
        {
            Frame f = _stack.Peek();
            if (k == null)
            {
                if (f.Arr == null) throw new FormatException("这里应该在数组里");
                if (f.Next >= f.Arr.Count) throw new FormatException("数组提前结束");
                return f.Arr[f.Next++];
            }
            if (f.Obj == null) throw new FormatException("这里应该在对象里：" + k);
            object v;
            return f.Obj.TryGetValue(k, out v) ? v : null;
        }

        public override long L(string k, long v) { return RecJson.Long(Take(k)); }
        public override bool B(string k, bool v) { object o = Take(k); return o is bool && (bool)o; }
        public override string S(string k, string v) { return Take(k) as string; }
        public override double D(string k, double v) { object o = Take(k); return o is double ? (double)o : o is long ? (long)o : 0; }

        protected internal override bool BeginObj(string k, bool isNull)
        {
            var d = Take(k) as Dictionary<string, object>;
            if (d == null) return false;
            _stack.Push(new Frame { Obj = d });
            return true;
        }
        protected internal override void EndObj() { _stack.Pop(); }
        protected internal override int BeginArr(string k, int count, bool isNull)
        {
            var l = Take(k) as List<object>;
            if (l == null) return -1;
            _stack.Push(new Frame { Arr = l });
            return l.Count;
        }
        protected internal override void EndArr() { _stack.Pop(); }
        protected internal override bool NullElem(bool isNull)
        {
            Frame f = _stack.Peek();
            if (f.Arr != null && f.Next < f.Arr.Count && f.Arr[f.Next] == null) { f.Next++; return true; }
            return false;
        }
    }
}
