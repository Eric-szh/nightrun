using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRead;
    using static NightRun.Rules.FieldRows<NightRun.Rules.MarkKind>;


    public sealed class MarkKind
    {

        public string Id;
        public string Source, Label;
        public string What { get { return "register_mark " + Label; } }
        public string[] Pictures;

        public bool OnWall;

        public bool Darken;

        public int Max = 60;

        private static readonly FieldTable<MarkKind> Table = new FieldTable<MarkKind>(
            Must("pictures", "一串图名，每次随便挑一张。先找你模组的图，再找长夜现成的", "A list of picture names, one is picked each time. Your mod's pictures are searched first, then The Long Night's", (k, v) =>
            {
                k.Pictures = FieldRead.Names(v);
                return k.Pictures == null ? "要一串图名" : null;
            }),
            Opt("on", "落在哪：floor 地面（不写就是），wall 墙和箱子", "Where it lands: floor (default), or wall for walls and containers",
                (k, v) => Pick(v, new[] { "floor", "wall" }, new[] { false, true }, x => k.OnWall = x)),
            Flag("darken", "写真：图当成压暗用，砖缝透出来；不写是直接盖上去", "true: the picture darkens what is under it, so the joints show through; it is drawn on top if left out", (k, x) => k.Darken = x),
            Kept("max", "一间房最多留几个，1 到 200，不写是 60", "How many a room keeps at most, 1 to 200, default 60", 1, 200, k => k.What, (k, n) => k.Max = n));


        internal static MarkKind Read(string source, string name, Row row)
        {
            var k = new MarkKind { Id = AllyDef.Full(source, name), Source = source, Label = name };
            return Table.Read(k, row ?? new Row(), FieldLog.Say(source, k.What, (at, why, v, refuse) => refuse ? why : at + " 写错了，当没写")) ? k : null;
        }


        internal static Dictionary<string, string> Help() { return Table.Help(); }
    }


    public sealed class SceneMarksState : RoomState
    {
        private const int Width = 5;
        private int[] _at = new int[0];
        private string[] _kinds = new string[0];

        private int _next;

        public struct Mark { public string Kind; public Pos Cell; public int X, Y, No; }

        public override string Id { get { return "scene_marks"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return _next == 0; } }
        public override BattleState Copy() { return new SceneMarksState { _at = (int[])_at.Clone(), _kinds = (string[])_kinds.Clone(), _next = _next }; }

        public override void Visit(RecVisitor v)
        {
            _at = v.IA("at", _at) ?? new int[0];
            _kinds = v.SA("kinds", _kinds) ?? new string[0];
            _next = v.I("next", _next);
            if (_at.Length != _kinds.Length * Width) throw new FormatException("痕迹，个数和位置对不上");
        }


        public static List<Mark> All(Battle b)
        {
            SceneMarksState s = b.States.Get<SceneMarksState>();
            return s == null ? new List<Mark>() : s.List();
        }


        public List<Mark> List()
        {
            var l = new List<Mark>();
            for (int i = 0; i < _kinds.Length; i++)
                l.Add(new Mark { Kind = _kinds[i], Cell = new Pos(_at[i * Width], _at[i * Width + 1]), X = _at[i * Width + 2], Y = _at[i * Width + 3], No = _at[i * Width + 4] });
            return l;
        }


        internal static void Leave(Battle b, MarkKind k, Pos cell, int x, int y)
        {
            SceneMarksState s = b.States.Get<SceneMarksState>();
            if (s == null) b.States.Put(s = new SceneMarksState());
            s.Add(k, cell, x, y);
        }

        public void Add(MarkKind k, Pos cell, int x, int y)
        {
            var kinds = new List<string>(_kinds);
            var at = new List<int>(_at);
            kinds.Add(k.Id);
            at.AddRange(new[] { cell.X, cell.Y, x, y, _next });
            if (kinds.FindAll(n => n == k.Id).Count > k.Max)
            {
                int old = kinds.IndexOf(k.Id);
                kinds.RemoveAt(old);
                at.RemoveRange(old * Width, Width);
            }
            _kinds = kinds.ToArray();
            _at = at.ToArray();
            _next++;
        }
    }

    internal abstract partial class UnitCalls
    {

        private Row LeaveMark(Row a)
        {
            object v;
            string id = a.TryGetValue("kind", out v) ? v as string : null;
            MarkKind k = id == null ? null : B.Guns.Mods.MarkOf(AllyDef.Full(Source, id));
            if (k == null) { ModRegistry.Say(Source, "mark 的 kind 没登记过：" + id); return Deals.No("kind"); }
            Pos c;
            if (!RoomCell(B, a.TryGetValue("cell", out v) ? v : a, out c)) return Deals.No("cell");
            int[] at = null;
            if (a.TryGetValue("at", out v) && v != null)
            {
                at = v as int[];
                if (at == null || at.Length != 2) { ModRegistry.Say(Source, "mark 的 at 要 int[] 两个百分数，比如 new[] { 50, 50 }"); return Deals.No("at"); }
            }
            SceneMarksState.Leave(B, k, c, at != null ? Math.Max(0, Math.Min(100, at[0])) : -1, at != null ? Math.Max(0, Math.Min(100, at[1])) : -1);
            return new Row(1) { { "ok", true } };
        }
    }
}
