using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum ActPick { None, Unit, Near, Cell, Dir, Dir8, Thing }

    public enum ActSide { Foe, Ally, Ours, Any }





    public sealed class ActDef
    {

        public readonly string Id;
        public readonly string Source, Name;
        internal string What { get { return Source + " 的 " + Name; } }


        public string NameKey { get; internal set; }

        public string Icon { get; internal set; }
        public ActPick Pick { get; internal set; }
        public ActSide Side { get; internal set; }

        public bool Sight { get; internal set; }
        public bool Fallen { get; internal set; }

        public string Group { get; internal set; }

        public string GroupIcon { get; internal set; }

        public ActPlace Place { get; internal set; }

        public StrikeCamera Camera { get; internal set; }

        public bool KeepsTarget { get; internal set; }

        internal string[] On;
        internal bool Others;


        internal bool Hero = true;
        internal string[] Kinds = new string[0];

        internal ModStats.StateNeed State;
        internal HashSet<string> Items;

        internal HashSet<string> Packs;

        internal AllyValue Desc, Range, ApCost, StaminaCost, Noise, Can, Cells, At;
        internal readonly Action<Dictionary<string, object>> Do;

        internal int? TalkOf;

        internal SitePerson Person;

        internal int? With;

        internal TurretButton Part;
        public bool Talks { get { return Person != null; } }

        internal ActDef(string source, string name, Action<Dictionary<string, object>> act)
        {
            Id = AllyDef.Key(source, name); Source = source; Name = name; Do = act; Sight = true;
        }

        internal const string Refused = ActRules.Refused;


        internal bool Run(Battle b, Unit u, in ActionQuote q) { return ActRules.Run(b, u, q); }
    }


    public enum ActPlace { Middle, Left, Right }


    public sealed class ActSlot
    {

        public readonly string Group;

        public string Icon { get; internal set; }
        public ActPlace Place { get; internal set; }
        public readonly List<ActDef> Acts = new List<ActDef>();

        internal ActSlot(string group) { Group = group; }
    }


    public sealed class ActLabel
    {

        public readonly int? Ap;
        public readonly int Stamina;

        public readonly int? Reach;

        public readonly AllyText Desc;

        internal ActLabel(int? ap, int stamina, int? reach, AllyText desc) { Ap = ap; Stamina = stamina; Reach = reach; Desc = desc; }
    }





    internal static class LineWay
    {

        internal static readonly string[] Names = { "right", "down", "left", "up", "down_right", "down_left", "up_left", "up_right" };
        internal static readonly Pos[] Vec = { new Pos(1, 0), new Pos(0, 1), new Pos(-1, 0), new Pos(0, -1), new Pos(1, 1), new Pos(-1, 1), new Pos(-1, -1), new Pos(1, -1) };


        internal static int Count(ActPick pick) { return pick == ActPick.Dir ? 4 : pick == ActPick.Dir8 ? Vec.Length : 0; }


        internal static int Picked(ActPick pick, Pos from, Pos at, Dir facing) { return pick == ActPick.Dir ? (int)DirUtil.Toward(from, at, facing) : Toward(from, at); }


        internal static int Toward(Pos from, Pos at)
        {
            int dx = at.X - from.X, dy = at.Y - from.Y, big = Math.Max(Math.Abs(dx), Math.Abs(dy)), small = Math.Min(Math.Abs(dx), Math.Abs(dy));
            bool slant = small * 1000 > big * 414;
            var v = new Pos(slant || Math.Abs(dx) == big ? Math.Sign(dx) : 0, slant || Math.Abs(dx) != big ? Math.Sign(dy) : 0);
            return Array.IndexOf(Vec, v);
        }
    }


    internal struct ActChoice
    {
        internal Unit Target;
        internal Pos? Cell;
        internal Dir? Dir;

        internal int? Way;

        internal Pos? Step { get { return Way != null ? LineWay.Vec[Way.Value] : Dir != null ? DirUtil.ToVec(Dir.Value) : (Pos?)null; } }

        internal AllyPack Pack;
    }


    public sealed class ActEffect
    {

        public string What;

        public int UnitId = -1;
        public Pos Cell;

        public int Lo, Hi;

        public bool Soft;

        public string Id;

        public List<Pos> Path;
    }





    internal sealed class ActMemo
    {
        private readonly Dictionary<MemoKey, object> _known = new Dictionary<MemoKey, object>();
        private ulong _stamp;
        private Grid _grid;

        internal struct MemoKey : IEquatable<MemoKey>
        {
            internal AllyValue Of;
            internal int Actor, Target, Cell, Dir;
            internal long Pack;
            public bool Equals(MemoKey o) { return ReferenceEquals(Of, o.Of) && Actor == o.Actor && Target == o.Target && Cell == o.Cell && Dir == o.Dir && Pack == o.Pack; }
            public override bool Equals(object o) { return o is MemoKey && Equals((MemoKey)o); }
            public override int GetHashCode() { unchecked { return (((System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Of) * 397 ^ Actor) * 397 ^ Target) * 397 ^ Cell) * 397 ^ Dir ^ (int)Pack * 7919; } }
        }


        internal static Dictionary<MemoKey, object> For(Battle b)
        {
            ActMemo m = b.Guns.Acts ?? (b.Guns.Acts = new ActMemo());
            ulong now = Stamp(b);
            if (now != m._stamp || m._grid != b.Grid) { m._known.Clear(); m._stamp = now; m._grid = b.Grid; }
            return m._known;
        }





        private static ulong Stamp(Battle b)
        {
            ulong h = 1469598103934665603UL;
            Mix(ref h, b.Round);
            Mix(ref h, b.Masked ? 1 : 0);
            Mix(ref h, b.Player.Id);
            Mix(ref h, b.Guns.Purse.Cash);
            b.Guns.Pockets.Mix(ref h);
            Bag(ref h, b.States);
            for (int i = 0; i < b.Doors.Count; i++) Mix(ref h, b.Doors[i].Open ? 1 : 0);
            for (int i = 0; i < b.Units.Count; i++)
            {
                Unit u = b.Units[i];
                Mix(ref h, u.Id); Mix(ref h, u.Pos.X); Mix(ref h, u.Pos.Y); Mix(ref h, u.Hp); Mix(ref h, u.MaxHp); Mix(ref h, u.Pain); Mix(ref h, u.Down ? 1 : 0);
                Mix(ref h, u.AP); Mix(ref h, u.Stamina); if (u.Cells != null) Mix(ref h, u.Cells.Count); Mix(ref h, FireKey.ArmorOf(u)); Mix(ref h, FireKey.AimOf(u));
                Mix(ref h, u.Mood == Mood.Hostile ? 1 : 0);
                Mix(ref h, ModFacts.HasGun(u) ? 1 : 0);
                Bag(ref h, u.States);
            }
            foreach (HeldItem g in b.Hero.Hands)
                if (g != null && g.Weapon != null && g.Weapon.No != 0) { Mix(ref h, g.Weapon.No); Mix(ref h, g.Loaded); Mix(ref h, (int)g.Weapon.Mode); }
            return h;
        }

        internal static void Bag(ref ulong h, StateBag bag)
        {
            for (int i = 0; i < bag.Count; i++)
            {
                var s = bag[i] as ModState;
                if (s != null) s.Mix(ref h);
                else if (bag[i] is AllyPacksState) ((AllyPacksState)bag[i]).Mix(ref h);
                else if (bag[i] is GunStatesState) ((GunStatesState)bag[i]).Mix(ref h);
                else if (bag[i] is PinnedState) ((PinnedState)bag[i]).Mix(ref h);
                else if (bag[i] is BleedState) Mix(ref h, ((BleedState)bag[i]).On ? 1 : 0);
                else if (bag[i] is PoolsState) ((PoolsState)bag[i]).Mix(ref h);
            }
            Mix(ref h, -1);
        }

        internal static void Mix(ref ulong h, int n) { unchecked { h = (h ^ (uint)n) * 1099511628211UL; } }
    }
}
