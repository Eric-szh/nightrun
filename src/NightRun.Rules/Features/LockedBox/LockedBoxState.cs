using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum LockOpen { No, Clean, Wrong, Pry }


    public sealed class LockedBox
    {

        public int Id { get; internal set; }

        public string KindId { get; internal set; }
        public Pos At { get; internal set; }

        public bool Free { get; internal set; }

        public bool Hired { get; internal set; }

        public bool Allowed { get { return Free || Hired; } }
        internal ulong Seed;

        private List<int> _opened = new List<int>();

        private ulong _off0, _off1;

        private int _left, _paidRound;


        public int Layer { get { return _opened.Count; } }

        public LockOpen How(int layer) { return layer < _opened.Count ? (LockOpen)_opened[layer] : LockOpen.No; }


        public ulong Off(int layer) { return layer == 0 ? _off0 : _off1; }

        public LockBoard Board(LockedBoxKind k, int layer) { return k.Board(Seed, layer); }


        public int StepsLeft(int round) { return _paidRound == round ? _left : 0; }

        internal void Pay(int round, int perAp) { _paidRound = round; _left = perAp; }

        internal void TakeOff(LockBoard b, int no)
        {
            if (Layer == 0) _off0 |= 1UL << no; else _off1 |= 1UL << no;
        }

        internal void Step() { _left--; }

        internal void Open(LockBoard b, LockOpen how)
        {
            foreach (LockPart p in b.Parts) if (p.Kind == LockPartKind.Lock || p.Kind == LockPartKind.Cover) TakeOff(b, p.No);
            _opened.Add((int)how);
        }

        internal LockedBox Copy()
        {
            var c = (LockedBox)MemberwiseClone();
            c._opened = new List<int>(_opened);
            return c;
        }


        internal LockedBox Left()
        {
            LockedBox c = Copy();
            c._left = c._paidRound = 0;
            return c;
        }

        internal static void Visit(RecVisitor v, LockedBox b)
        {
            b.Id = v.I("Id", b.Id);
            b.KindId = v.S("Kind", b.KindId);
            b.At = v.P("At", b.At);
            b.Free = v.B("Free", b.Free);
            b.Hired = v.B("Hired", b.Hired);
            b.Seed = v.U("Seed", b.Seed);
            b._opened = v.ILst("Opened", b._opened) ?? new List<int>();
            b._off0 = v.U("Off0", b._off0);
            b._off1 = v.U("Off1", b._off1);
            b._left = v.I("Left", b._left);
            b._paidRound = v.I("PaidRound", b._paidRound);
        }
    }


    public sealed class LockedBoxState : RoomState
    {
        private readonly List<LockedBox> _all = new List<LockedBox>();

        private string _tools = "";

        public override string Id { get { return "locked_box"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return _all.Count == 0; } }

        public IReadOnlyList<LockedBox> All { get { return _all; } }

        public override BattleState Copy()
        {
            var s = new LockedBoxState { _tools = _tools };
            foreach (LockedBox b in _all) s._all.Add(b.Copy());
            return s;
        }

        public override void Visit(RecVisitor v)
        {
            LockedBox[] was = _all.ToArray(), now = v.AO("Boxes", was, LockedBox.Visit);
            _tools = v.S("Tools", _tools) ?? "";
            if (!v.Reading) return;
            _all.Clear();
            if (now != null) _all.AddRange(now);
        }

        internal bool Has(string tool) { return tool.Length == 0 || Array.IndexOf(_tools.Split(','), tool) >= 0; }

        internal LockedBox Find(int container) { return _all.Find(b => b.Id == container); }
        internal LockedBox At(Pos p) { return _all.Find(b => b.At == p); }
        internal LockedBox OfKind(string kind) { return _all.Find(b => b.KindId == kind); }


        internal bool Differs(ModBook mods, Func<string, bool> carried) { return Carried(mods, carried) != _tools; }

        internal void Carry(ModBook mods, Func<string, bool> carried) { _tools = Carried(mods, carried); }


        private static readonly Dictionary<string, string> StandIns = new Dictionary<string, string> { { "screwdriver", "parts_organizer" }, { Alarms.WireCutterId, "wire_spooler" } };

        private string Carried(ModBook mods, Func<string, bool> carried)
        {
            var got = new List<string>();
            string other;
            foreach (LockedBox b in _all)
            {
                LockedBoxKind k = mods.LockedBoxOf(b.KindId);
                if (k != null) foreach (string t in new[] { k.Screwdriver, k.Cutter }) if (t.Length > 0 && !got.Contains(t) && (carried(t) || StandIns.TryGetValue(t, out other) && carried(other))) got.Add(t);
            }
            return string.Join(",", got);
        }


        public static LockedBox Put(RoomSetup s, LockedBoxKind k, Pos at, ulong seed, bool free = false)
        {
            LockedBoxState all = s.States.Get<LockedBoxState>();
            if (all == null) s.States.Put(all = new LockedBoxState());
            var b = new LockedBox { KindId = k.Id, At = at, Free = free, Seed = Placements.Mix(seed, 0x4C4F434B424F58UL + (ulong)all._all.Count) };
            all._all.Add(b);
            return b;
        }




        internal static void Start(Battle b, RoomMemory mem)
        {
            LockedBoxState s = b.States.Get<LockedBoxState>();
            if (mem != null && mem.LockedBoxes != null)
            {
                var was = (LockedBoxState)mem.LockedBoxes.Copy();
                foreach (LockedBox x in was._all) { LockedBox now = s != null ? s.At(x.At) : null; if (now != null) { x.Free = now.Free; x.Hired = now.Hired; } }
                if (s != null) was._tools = s._tools;
                b.States.Put(s = was);
            }
            if (s == null) return;
            foreach (LockedBox x in s._all)
            {
                x.Id = b.Containers.Count;
                b.Grid.Set(x.At, Terrain.HalfCover);
                b.Containers.Add(new Container { Id = x.Id, Pos = x.At, Locked = true });
            }
        }


        internal static void Remember(Battle b, RoomMemory m)
        {
            LockedBoxState s = b.States.Get<LockedBoxState>();
            if (s == null) return;
            m.LockedBoxes = new LockedBoxState();
            foreach (LockedBox x in s._all) m.LockedBoxes._all.Add(x.Left());
        }
    }
}
