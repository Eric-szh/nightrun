using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public sealed class PoolsState : RoomState
    {
        public struct Pool
        {
            public Pos Pos; public int Left, Damage, Pain; public string Card;

            public string KindId;

            public int No, Radius, Spare, Leave, Owner;

            public int HpMax, Hurt, Pending;

            public Pos From;

            public int Hp { get { return HpMax > 0 ? Math.Max(0, HpMax - Hurt) : 0; } }

            public string Source, Look;
            internal GroundKind Kind;

            internal string PictureName { get { return Look ?? Kind.PictureAt(Pos); } }

            internal List<Pos> Cells { get { return Kind.CellsAt(Pos); } }

            internal bool Covers(Pos c) { return c.Y == Pos.Y && c.X >= Pos.X && c.X < Pos.X + Kind.Width; }

            internal bool Triggers(Unit t) { return Kind.Sides(t) && (Damage > 0 || Pain > 0 || Kind.Bleed || Kind.Enter != null || Kind.Once); }

            internal bool Hurts(Battle b, Unit t) { return Kind.Sides(t) && (Damage > 0 && !(Radius >= 0 && b.BlastSpares(GroundKind.SpareOf(Spare), t)) || Pain > 0 || Kind.Bleed); }

            internal bool Harmless(Battle b, Unit t) { return Radius >= 0 && b.BlastSpares(GroundKind.SpareOf(Spare), t) && !Hurts(b, t); }
        }

        private const int Width = 5, More = 5, Who = 3, Tough = 3;

        private int[] _data = new int[0];
        private string[] _cards = new string[0];

        private int[] _more = new int[0];
        private string[] _who = new string[0];

        private int[] _hp = new int[0];

        private int[] _from = new int[0];

        private int _next;

        public override string Id { get { return "pools"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return _cards.Length == 0 && _next == 0; } }
        public override BattleState Copy() { return new PoolsState { _data = (int[])_data.Clone(), _cards = (string[])_cards.Clone(), _more = (int[])_more.Clone(), _who = (string[])_who.Clone(), _hp = (int[])_hp.Clone(), _from = (int[])_from.Clone(), _next = _next }; }

        internal void Mix(ref ulong h)
        {
            foreach (int n in _data) ActMemo.Mix(ref h, n);
            foreach (int n in _more) ActMemo.Mix(ref h, n);
            foreach (int n in _hp) ActMemo.Mix(ref h, n);
            ActMemo.Mix(ref h, _cards.Length);
        }

        public override void Visit(RecVisitor v)
        {
            _data = v.IA("data", _data) ?? new int[0];
            _cards = v.SA("cards", _cards) ?? new string[0];
            if (v.Reading || _more.Length > 0) _more = v.IA("more", _more) ?? new int[0];
            if (v.Reading || _who.Length > 0) _who = v.SA("who", _who) ?? new string[0];
            if (v.Reading || _hp.Length > 0) _hp = v.IA("hp", _hp) ?? new int[0];
            if (v.Reading || _from.Length > 0) _from = v.IA("from", _from) ?? new int[0];
            _next = v.I("next", _next);
            int n = _cards.Length;
            if (_data.Length != n * Width || _more.Length != 0 && _more.Length != n * More || _who.Length != _more.Length / More * Who
                || _hp.Length != 0 && _hp.Length != n * Tough || _from.Length != 0 && _from.Length != n * 2)
                throw new FormatException("地上的东西，格数和数对不上");
        }

        private Pool At(Battle b, int i)
        {
            var p = new Pool { Pos = new Pos(_data[i * Width], _data[i * Width + 1]), Left = _data[i * Width + 2], Damage = _data[i * Width + 3], Pain = _data[i * Width + 4], Card = _cards[i], Radius = -1, Owner = -1 };
            if (_more.Length > 0)
            {
                p.No = _more[i * More]; p.Radius = _more[i * More + 1]; p.Spare = _more[i * More + 2]; p.Leave = _more[i * More + 3]; p.Owner = _more[i * More + 4];
                p.KindId = _who[i * Who]; p.Source = _who[i * Who + 1]; p.Look = _who[i * Who + 2];
            }
            if (_hp.Length > 0) { p.HpMax = _hp[i * Tough]; p.Hurt = _hp[i * Tough + 1]; p.Pending = _hp[i * Tough + 2]; }
            if (_from.Length > 0) p.From = new Pos(_from[i * 2], _from[i * 2 + 1]);
            p.Kind = GroundKinds.Of(b, p.KindId);
            return p;
        }


        public static List<Pool> All(Battle b)
        {
            var l = new List<Pool>();
            PoolsState s = b.States.Get<PoolsState>();
            for (int i = 0; s != null && i < s._cards.Length; i++) l.Add(s.At(b, i));
            return l;
        }


        internal static int Issued(Battle b) { PoolsState s = b.States.Get<PoolsState>(); return s != null ? s._next : 0; }


        public static Pool? On(Battle b, Pos c)
        {
            foreach (Pool p in All(b)) if (p.Pos == c && p.Kind.Form == GroundForm.Patch) return p;
            return null;
        }


        public static Pool? Thing(Battle b, Pos c)
        {
            foreach (Pool p in All(b)) if (p.Covers(c) && p.Kind.Form != GroundForm.Patch) return p;
            return null;
        }


        public static List<Pos> Span(Battle b, Pos c)
        {
            Pool? on = Thing(b, c);
            return on != null ? on.Value.Cells : new List<Pos> { c };
        }


        internal static Pool? Under(Battle b, Unit t, Pos c)
        {
            foreach (Pool p in All(b)) if (p.Pos == c && p.Hurts(b, t)) return p;
            return null;
        }


        internal static bool Any(Battle b, Unit t) { return All(b).Exists(p => p.Triggers(t)); }


        internal static bool Meets(Battle b, Unit t, Pos c) { return All(b).Exists(p => p.Pos == c && p.Triggers(t)); }


        internal static void Keep(Battle b, List<Pool> pools) { Set(b, pools); }
        internal static void Keep(Battle b, List<Pool> pools, int next) { Set(b, pools, next); }

        internal static void Set(Battle b, List<Pool> pools) { Set(b, pools, Issued(b)); }

        internal static void Set(Battle b, List<Pool> pools, int next)
        {
            if (pools.Count == 0 && next == 0) { b.States.Drop<PoolsState>(); return; }
            int n = pools.Count;
            bool more = pools.Exists(p => p.KindId != null);
            var s = new PoolsState { _data = new int[n * Width], _cards = new string[n], _more = new int[more ? n * More : 0], _who = new string[more ? n * Who : 0], _next = next };
            if (pools.Exists(p => p.HpMax > 0)) s._hp = new int[n * Tough];
            if (pools.Exists(p => p.Pending > 0)) s._from = new int[n * 2];
            for (int i = 0; i < n; i++)
            {
                Pool p = pools[i];
                if (s._from.Length > 0) { s._from[i * 2] = p.From.X; s._from[i * 2 + 1] = p.From.Y; }
                new[] { p.Pos.X, p.Pos.Y, p.Left, p.Damage, p.Pain }.CopyTo(s._data, i * Width);
                s._cards[i] = p.Card;
                if (s._hp.Length > 0) new[] { p.HpMax, p.Hurt, p.Pending }.CopyTo(s._hp, i * Tough);
                if (!more) continue;
                new[] { p.No, p.Radius, p.Spare, p.Leave, p.Owner }.CopyTo(s._more, i * More);
                new[] { p.KindId, p.Source, p.Look }.CopyTo(s._who, i * Who);
            }
            b.States.Put(s);
        }


        public static void Lay(Battle b, List<Pos> cells, ModCard m)
        {
            List<Pool> all = All(b).FindAll(p => p.Kind.Form != GroundForm.Patch || !cells.Contains(p.Pos));
            foreach (Pos c in cells) if (!b.ClosedDoorAt(c)) all.Add(new Pool { Pos = c, Left = m.Leave.Rounds, Damage = m.Leave.Damage, Pain = m.Leave.Pain, Card = m.Id, Radius = -1, Owner = -1 });
            Set(b, all);
        }


        internal static void Burn(Battle b, Unit t, Pos at)
        {
            List<Pool> here = All(b).FindAll(p => p.Pos == at && p.Triggers(t));
            here.Sort((x, y) => (x.Kind.Form == GroundForm.Patch ? 0 : 1).CompareTo(y.Kind.Form == GroundForm.Patch ? 0 : 1));
            foreach (Pool p in here)
            {
                if (t.Down || b.IsOver) return;

                if (p.KindId != null && !All(b).Exists(q => q.No == p.No)) continue;
                int rehearsed = b.Rehearsed != null ? b.Rehearsed.Count : 0;
                if (p.KindId == null) b.PoolHurt(t, p); else b.GroundFire(t, p);

                for (int i = rehearsed; b.Rehearsed != null && i < b.Rehearsed.Count; i++) b.Rehearsed[i].Pool = true;
            }
        }


        internal static void RoundEnd(Battle b)
        {
            if (b.States.Get<PoolsState>() == null || b.IsOver) return;
            List<Pool> before = All(b);
            foreach (Unit t in b.Units.FindAll(x => !x.Down)) Burn(b, t, t.Pos);
            var left = new List<Pool>();
            var over = new List<Pool>();
            foreach (Pool p in All(b))
            {
                bool old = before.Exists(o => o.KindId == p.KindId && o.No == p.No && o.Pos == p.Pos);
                if (old && p.Left == 1) { over.Add(p); continue; }
                Pool q = p;
                if (old && q.Left > 1) q.Left--;
                left.Add(q);
            }
            Set(b, left);
            foreach (Pool p in over) if (p.KindId != null) b.GroundEnded(p, "time");
        }
    }
}
