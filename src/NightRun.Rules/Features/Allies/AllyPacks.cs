using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum PackAt { Slot, Field, Room, Next }





    public sealed class AllyPack
    {

        public long No;
        public string Item, Kind;
        public PackAt At;

        public bool Handy = true;

        public int Hp = -1;
        public StateBag States = new StateBag();

        public ArmorPiece[] Worn;

        public int Ap = -1, ApRound;

        public int Pain, Stun;

        public bool Unsaved;

        public int Broken;

        public CellCharge Cell;

        public bool Hid;




        public string CellStuck;

        public bool HasCell { get { return Cell.MaxEnergy > 0; } }

        public bool Away { get { return At == PackAt.Field || At == PackAt.Room; } }

        public AllyPack Copy()
        {
            var p = (AllyPack)MemberwiseClone();
            p.States = States.Copy();
            p.Worn = CopyWorn(Worn);
            return p;
        }

        internal static ArmorPiece[] CopyWorn(ArmorPiece[] worn) { return worn == null ? null : Array.ConvertAll(worn, x => x.Clone()); }

        internal static void Visit(RecVisitor v, AllyPack p)
        {
            p.No = v.L("No", p.No);
            p.Item = v.S("Item", p.Item);
            p.Kind = v.S("Kind", p.Kind);
            p.At = (PackAt)v.I("At", (int)p.At);
            p.Handy = !v.B("Off", !p.Handy);
            p.Hp = v.I("Hp1", p.Hp + 1) - 1;
            p.Ap = v.I("Ap1", p.Ap + 1) - 1;
            p.ApRound = v.I("ApRound", p.ApRound);
            p.Pain = v.I("Pain", p.Pain);
            p.Stun = v.I("Stun", p.Stun);
            p.Unsaved = v.B("Unsaved", p.Unsaved);
            p.Broken = v.I("Broken", p.Broken);
            if (v.Reading || p.Worn != null) p.Worn = RecCodec.ArmorPieces(v, "Worn", p.Worn);
            v.States("states", p.States);
            p.Hid = v.B("Hid", p.Hid);
            p.CellStuck = v.S("CellStuck", p.CellStuck);
            int shots = v.I("CellShots", p.Cell.Shots), cap = v.I("CellCap", p.Cell.Cap), type = v.I("CellType", p.Cell.Type);
            p.Cell = new CellCharge(shots, cap, type, v.I("CellEnergy", p.Cell.Energy), v.I("CellMax", p.Cell.MaxEnergy), v.I("CellPer", p.Cell.PerShot));
        }

        internal void Mix(ref ulong h)
        {
            ActMemo.Mix(ref h, (int)No); ActMemo.Mix(ref h, (int)At); ActMemo.Mix(ref h, Handy ? 1 : 0); ActMemo.Mix(ref h, Hp); ActMemo.Mix(ref h, Ap); ActMemo.Mix(ref h, ApRound);
            ActMemo.Mix(ref h, Cell.Energy); ActMemo.Mix(ref h, Cell.MaxEnergy);
            if (CellStuck != null) ActMemo.Mix(ref h, 1);
            if (Hid) ActMemo.Mix(ref h, 2);
            ActMemo.Bag(ref h, States);
        }
    }


    public sealed class AllyPacksState : UnitState
    {
        private readonly List<AllyPack> _all = new List<AllyPack>();
        private static readonly AllyPack[] None = new AllyPack[0];

        public override string Id { get { return "ally_packs"; } }
        public override Ends Ends { get { return Ends.Trip; } }
        public override bool Blank { get { return _all.Count == 0; } }

        public override BattleState Copy()
        {
            var s = new AllyPacksState();
            foreach (AllyPack p in _all) s._all.Add(p.Copy());
            return s;
        }

        public override void Visit(RecVisitor v)
        {

            List<AllyPack> l = v.LO("Packs", v.Reading ? new List<AllyPack>() : _all, AllyPack.Visit);
            if (!v.Reading) return;
            _all.Clear();
            if (l != null) _all.AddRange(l);
        }

        internal void Mix(ref ulong h) { foreach (AllyPack p in _all) p.Mix(ref h); }


        public static IReadOnlyList<AllyPack> In(StateBag bag)
        {
            AllyPacksState s = bag != null ? bag.Get<AllyPacksState>() : null;
            return s != null ? (IReadOnlyList<AllyPack>)s._all : None;
        }

        public static AllyPack Of(StateBag bag, long no)
        {
            foreach (AllyPack p in In(bag)) if (p.No == no) return p;
            return null;
        }

        internal static void Add(StateBag bag, AllyPack p)
        {
            AllyPacksState s = bag.Get<AllyPacksState>();
            if (s == null) bag.Put(s = new AllyPacksState());
            s._all.Add(p);
        }

        internal static void Drop(StateBag bag, AllyPack p)
        {
            AllyPacksState s = bag.Get<AllyPacksState>();
            if (s != null && s._all.Remove(p) && s.Blank) bag.Drop<AllyPacksState>();
        }
    }


    public sealed class AllyItemState : UnitState
    {
        public long No { get; private set; }

        public bool Part { get; private set; }

        public AllyItemState(long no, bool part = false) { No = no; Part = part; }

        public override string Id { get { return "ally_item"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return No == 0; } }
        public override BattleState Copy() { return new AllyItemState(No, Part); }
        public override void Visit(RecVisitor v) { No = v.L("No", No); Part = v.B("Part", Part); }
    }


    public sealed class AllyStaysState : UnitState
    {
        public override string Id { get { return "ally_stays"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return false; } }
        public override BattleState Copy() { return new AllyStaysState(); }
        public override void Visit(RecVisitor v) { v.B("On", true); }
    }
}
