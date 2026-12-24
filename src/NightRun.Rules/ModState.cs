using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class ModStateDef
    {

        public readonly string Id;
        public readonly string Source, Name;
        public readonly Ends Ends;

        public readonly bool Room;

        public readonly string Badge;

        internal readonly string[] Vars;
        internal readonly int[] Start;

        internal ModStateDef(string source, string name, Ends ends, bool room, string badge, SortedDictionary<string, int> vars)
        {
            Id = Key(source, name); Source = source; Name = name; Ends = ends; Room = room; Badge = badge;
            Vars = new string[vars.Count]; Start = new int[vars.Count];
            vars.Keys.CopyTo(Vars, 0); vars.Values.CopyTo(Start, 0);
        }

        internal static string Key(string source, string name) { return source + ":" + name; }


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


        internal ModState(string id) { _id = id; _names = new string[0]; _vals = new int[0]; }

        internal ModState(ModStateDef d) { _id = d.Id; _ends = d.Ends; _names = (string[])d.Vars.Clone(); _vals = (int[])d.Start.Clone(); }

        public override string Id { get { return _id; } }
        public override Ends Ends { get { return _ends; } }
        public override bool Blank { get { return false; } }
        public override BattleState Copy() { return new ModState(_id) { _ends = _ends, _names = (string[])_names.Clone(), _vals = (int[])_vals.Clone() }; }

        public override void Visit(RecVisitor v)
        {
            _ends = (Ends)v.I("ends", (int)_ends);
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




        internal static void Write(StateBag bag, ModStateDef d, Dictionary<string, object> vars)
        {
            ModState s = bag.Find(d.Id);
            if (s == null) bag.Put(s = new ModState(d));
            if (vars == null) return;
            foreach (KeyValuePair<string, object> kv in vars)
            {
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
            var r = new Dictionary<string, object>(d.Vars.Length);
            for (int i = 0; i < d.Vars.Length; i++) r[d.Vars[i]] = s.Get(d.Vars[i]) ?? d.Start[i];
            return r;
        }


        public static void Move(StateBag from, StateBag to)
        {
            for (int i = 0; from != null && i < from.Count; i++) if (from[i] is ModState) to.Put(from[i]);
        }
    }
}
