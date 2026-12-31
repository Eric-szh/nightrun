using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum StateOn { Unit, Room, Gun }


    public sealed class ModStateDef
    {

        public readonly string Id;
        public readonly string Source, Name;
        public readonly Ends Ends;
        public readonly StateOn On;

        public readonly string Badge;

        internal readonly string[] Vars;
        internal readonly int[] Start;

        private HashSet<string> _quiet = new HashSet<string>();
        internal bool Quiet(string name) { return _quiet.Contains(name); }

        internal readonly string[] Lists;
        internal readonly int[][] ListStart;

        internal ModStateDef(string source, string name, Ends ends, StateOn on, string badge, SortedDictionary<string, int> vars, SortedDictionary<string, int[]> lists)
        {
            Id = Key(source, name); Source = source; Name = name; Ends = ends; On = on; Badge = badge;
            Vars = new string[vars.Count]; Start = new int[vars.Count];
            vars.Keys.CopyTo(Vars, 0); vars.Values.CopyTo(Start, 0);
            Lists = new string[lists.Count]; ListStart = new int[lists.Count][];
            lists.Keys.CopyTo(Lists, 0); lists.Values.CopyTo(ListStart, 0);
        }


        internal ModStateDef AddVars(IEnumerable<string> vars, IEnumerable<string> lists, HashSet<string> quiet)
        {
            var v = new SortedDictionary<string, int>(StringComparer.Ordinal);
            var l = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
            for (int i = 0; i < Vars.Length; i++) v[Vars[i]] = Start[i];
            for (int i = 0; i < Lists.Length; i++) l[Lists[i]] = ListStart[i];
            foreach (string n in vars) v[n] = 0;
            foreach (string n in lists) l[n] = new int[0];
            return new ModStateDef(Source, Name, Ends, On, Badge, v, l) { _quiet = quiet };
        }

        internal static string Key(string source, string name) { return source + ":" + name; }


        internal static ModStateDef OfTrait(TraitDef t)
        {
            return new ModStateDef(t.Source, t.Name, Ends.Trip, StateOn.Unit, null, new SortedDictionary<string, int>(StringComparer.Ordinal) { { "count", 0 } }, new SortedDictionary<string, int[]>(StringComparer.Ordinal));
        }




        internal StateBag BagIn(Battle b, StateBag person, StateBag hero, int gun)
        {
            switch (On)
            {
                case StateOn.Room: return b != null ? b.States : null;
                case StateOn.Gun: return GunStatesState.Of(hero, gun);
                default: return person;
            }
        }


        public object[] ValuesOf(ModState s) { return Array.ConvertAll(Vars, n => (object)(s.Get(n) ?? StartOf(n).Value)); }


        internal int? StartOf(string name)
        {
            int i = Array.BinarySearch(Vars, name, StringComparer.Ordinal);
            return i >= 0 ? Start[i] : (int?)null;
        }
    }





    public sealed class ModState : BattleState
    {
        private readonly string _id;
        private Ends _ends;
        private string[] _names;
        private int[] _vals;

        private string[] _lists;
        private int[][] _items;


        internal ModState(string id) { _id = id; _names = _lists = new string[0]; _vals = new int[0]; _items = new int[0][]; }

        internal ModState(ModStateDef d)
        {
            _id = d.Id; _ends = d.Ends;
            _names = Array.FindAll(d.Vars, n => !d.Quiet(n)); _vals = Array.ConvertAll(_names, n => d.StartOf(n).Value);
            _lists = Array.FindAll(d.Lists, n => !d.Quiet(n)); _items = Array.ConvertAll(_lists, n => d.ListStart[Array.BinarySearch(d.Lists, n, StringComparer.Ordinal)]);
        }

        public override string Id { get { return _id; } }
        public override Ends Ends { get { return _ends; } }
        public override bool Blank { get { return false; } }


        internal void Mix(ref ulong h)
        {
            ActMemo.Mix(ref h, _id.GetHashCode());
            for (int i = 0; i < _vals.Length; i++) { ActMemo.Mix(ref h, _names[i].GetHashCode()); ActMemo.Mix(ref h, _vals[i]); }
            for (int i = 0; i < _items.Length; i++) { ActMemo.Mix(ref h, _lists[i].GetHashCode()); ActMemo.Mix(ref h, _items[i].Length); foreach (int n in _items[i]) ActMemo.Mix(ref h, n); }
        }
        public override BattleState Copy()
        {
            return new ModState(_id) { _ends = _ends, _names = (string[])_names.Clone(), _vals = (int[])_vals.Clone(), _lists = (string[])_lists.Clone(), _items = (int[][])_items.Clone() };
        }

        public override void Visit(RecVisitor v)
        {
            _ends = (Ends)v.I("ends", (int)_ends);
            if (v.Reading || _lists.Length > 0)
            {
                string[] lists = v.SA("lists", _lists);
                int[][] items = v.IAA("items", _items);
                if (v.Reading) { _lists = lists ?? new string[0]; _items = items ?? new int[0][]; }
                if (_items.Length != _lists.Length) throw new FormatException("状态 " + _id + " 的几串数对不上");
            }
            if (!v.Reading && _names.Length == 0) return;
            string[] names = v.SA("vars", _names);
            int[] vals = v.IA("vals", _vals);
            if (!v.Reading) return;
            _names = names ?? new string[0];
            _vals = vals ?? new int[0];
            if (_vals.Length != _names.Length) throw new FormatException("状态 " + _id + " 的变量和数对不上");
        }


        public int? Get(string name)
        {
            int i = Array.BinarySearch(_names, name, StringComparer.Ordinal);
            return i >= 0 ? _vals[i] : (int?)null;
        }


        internal void Note(int by, int way) { Set("by", by); Set("way", way); }

        private void Set(string name, int value)
        {
            int i = Array.BinarySearch(_names, name, StringComparer.Ordinal);
            if (i >= 0) { _vals[i] = value; return; }
            i = ~i;
            var names = new List<string>(_names);
            var vals = new List<int>(_vals);
            names.Insert(i, name);
            vals.Insert(i, value);
            _names = names.ToArray();
            _vals = vals.ToArray();
        }

        internal int[] List(string name) { int i = Array.BinarySearch(_lists, name, StringComparer.Ordinal); return i >= 0 ? _items[i] : null; }

        private void SetList(string name, int[] value)
        {
            int i = Array.BinarySearch(_lists, name, StringComparer.Ordinal);
            if (i >= 0) { _items[i] = value; return; }
            i = ~i;
            var names = new List<string>(_lists);
            var items = new List<int[]>(_items);
            names.Insert(i, name);
            items.Insert(i, value);
            _lists = names.ToArray();
            _items = items.ToArray();
        }




        internal static bool Hang(Battle b, Unit u, ModStateDef d, Dictionary<string, object> vars)
        {
            if (!AllyRules.Takes(b, u, d.Id)) return false;
            Write(u.States, d, vars);
            return true;
        }





        internal static void Lend(StateBag bag, string what, string source, string name, StateOn on, int? level = null)
        {
            if (name == null) return;
            ModStateDef d = ModRegistry.Now.StateOf(source, name);
            if (d == null || d.On != on)
            {
                string why = "state 写的 " + name + (d == null ? " 没用 register_state 登过，不挂" : " 挂的地方不对，它的 on 要写 " + ModStats.Snake(on.ToString()) + "，不挂");
                if (ModRegistry.First(what + why)) ModRegistry.Say(what, why);
                return;
            }
            Write(bag, d, level != null && d.StartOf("level") != null ? new Dictionary<string, object> { { "level", level.Value } } : null);
        }


        internal static void TakeBack(StateBag bag, string source, string name)
        {
            ModStateDef d = ModRegistry.Now.StateOf(source, name);
            if (d != null) bag.Drop(d.Id);
        }


        internal static void Write(StateBag bag, ModStateDef d, Dictionary<string, object> vars)
        {
            ModState s = bag.Find(d.Id);
            if (s == null) bag.Put(s = new ModState(d));
            if (vars == null) return;
            foreach (KeyValuePair<string, object> kv in vars)
            {
                if (Array.BinarySearch(d.Lists, kv.Key, StringComparer.Ordinal) >= 0)
                {
                    var many = kv.Value as int[];
                    if (many == null) ModRegistry.Say(d.Id, "变量 " + kv.Key + " 要一串整数（int[]），不写"); else s.SetList(kv.Key, (int[])many.Clone());
                    continue;
                }
                int? n = ModRegistry.Whole(kv.Value);
                if (d.StartOf(kv.Key) == null) ModRegistry.Say(d.Id, "没登记过变量 " + kv.Key + "，不写");
                else if (n == null) ModRegistry.Say(d.Id, "变量 " + kv.Key + " 要整数，不写");
                else s.Set(kv.Key, n.Value);
            }
        }


        internal static Dictionary<string, object> Read(StateBag bag, ModStateDef d)
        {
            ModState s = bag != null ? bag.Find(d.Id) : null;
            if (s == null) return null;
            var r = new Dictionary<string, object>(d.Vars.Length + d.Lists.Length);
            for (int i = 0; i < d.Vars.Length; i++) r[d.Vars[i]] = s.Get(d.Vars[i]) ?? d.Start[i];
            for (int i = 0; i < d.Lists.Length; i++) r[d.Lists[i]] = (s.List(d.Lists[i]) ?? d.ListStart[i]).Clone();
            return r;
        }


        public static void Move(StateBag from, StateBag to)
        {
            for (int i = 0; from != null && i < from.Count; i++) if (from[i] is ModState || from[i] is GunStatesState) to.Put(from[i]);
        }
    }
}
