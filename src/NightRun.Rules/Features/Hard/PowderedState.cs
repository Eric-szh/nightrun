using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public sealed class PowderedState : UnitState
    {

        private int[] _rows = new int[0];

        public override string Id { get { return "powdered"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return _rows.Length == 0; } }
        public override BattleState Copy() { return new PowderedState { _rows = (int[])_rows.Clone() }; }

        public override void Visit(RecVisitor v) { _rows = v.IA("Rows", _rows) ?? new int[0]; }


        internal static bool Hang(Battle b, Unit by, Unit t)
        {
            if (!AllyRules.Takes(b, t, AllyFields.Powder)) return false;
            int nth = 0;
            if (!b.IsYou(t))
            {
                Set(t, by.Id, 0, 0, 0);
                List<int> mates = Keys.MatesOf(b, by.Id);
                for (; nth * 3 < mates.Count; nth++) Set(b.Find(mates[nth * 3]), by.Id, mates[nth * 3 + 1], mates[nth * 3 + 2], nth);
            }
            Set(t, by.Id, b.Round + 1, b.Round + Battle.PowderRounds, nth);
            return true;
        }


        public static int LeftOf(Unit t, int round)
        {
            PowderedState s = t != null ? t.State<PowderedState>() : null;
            int left = 0;
            for (int i = 0; s != null && i < s._rows.Length; i += 4)
                if (round >= s._rows[i + 1] && round <= s._rows[i + 2]) left = Math.Max(left, s._rows[i + 2] - round + 1);
            return left;
        }


        private static void Set(Unit t, int by, int from, int until, int nth)
        {
            PowderedState s = t.State<PowderedState>();
            if (s == null && until == 0) return;
            var l = new List<int>();
            for (int i = 0; s != null && i < s._rows.Length; i += 4)
                if (s._rows[i] != by) for (int k = 0; k < 4; k++) l.Add(s._rows[i + k]);
            if (until != 0) { l.Add(by); l.Add(from); l.Add(until); l.Add(nth); }
            if (l.Count == 0) { t.States.Drop<PowderedState>(); return; }
            t.States.Put(new PowderedState { _rows = l.ToArray() });
        }








        internal sealed class Keys
        {
            private int _from, _until;
            private List<int> _mates;

            internal bool Blank { get { return _from == 0 && _until == 0 && _mates == null; } }
            internal Keys Copy() { return new Keys { _from = _from, _until = _until, _mates = _mates != null ? new List<int>(_mates) : null }; }

            internal void VisitHero(RecVisitor v)
            {
                _from = v.I("PowderFrom", _from);
                _until = v.I("PowderUntil", _until);
            }

            internal void VisitMates(RecVisitor v) { _mates = v.ILst("PowderMates", _mates); }


            internal static Keys Of(Battle b, int by)
            {
                var k = new Keys();
                foreach (Unit t in b.Units)
                {
                    PowderedState s = b.IsYou(t) ? t.State<PowderedState>() : null;
                    for (int i = 0; s != null && i < s._rows.Length; i += 4)
                        if (s._rows[i] == by) { k._from = s._rows[i + 1]; k._until = s._rows[i + 2]; }
                }
                List<int> mates = MatesOf(b, by);
                if (mates.Count > 0) k._mates = mates;
                return k.Blank ? null : k;
            }


            internal static List<int> MatesOf(Battle b, int by)
            {
                var found = new List<int[]>();
                foreach (Unit t in b.Units)
                {
                    PowderedState s = b.IsYou(t) ? null : t.State<PowderedState>();
                    for (int i = 0; s != null && i < s._rows.Length; i += 4)
                        if (s._rows[i] == by) found.Add(new[] { t.Id, s._rows[i + 1], s._rows[i + 2], s._rows[i + 3] });
                }
                found.Sort((x, y) => x[3].CompareTo(y[3]));
                var l = new List<int>();
                foreach (int[] m in found) { l.Add(m[0]); l.Add(m[1]); l.Add(m[2]); }
                return l;
            }


            internal static void Spread(Battle b, List<KeyValuePair<int, RecVisitor>> read)
            {
                foreach (KeyValuePair<int, RecVisitor> kv in read) Spread(b, kv.Key, kv.Value.Powder);
            }


            private static void Spread(Battle b, int by, Keys k)
            {
                foreach (Unit t in b.Units)
                {
                    int from = 0, until = 0, nth = 0;
                    if (k != null && b.IsYou(t)) { from = k._from; until = k._until; }
                    else
                        for (int i = 0; k != null && k._mates != null && i + 2 < k._mates.Count; i += 3)
                            if (k._mates[i] == t.Id) { from = k._mates[i + 1]; until = k._mates[i + 2]; nth = i / 3; }
                    Set(t, by, from, until, nth);
                }
            }
        }
    }
}
