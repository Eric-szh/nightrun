using System;
using NightRunBuiltIn;

namespace NightRun.Rules
{

    public static class TurretParts
    {

        public const string TurretId = OwnTurret.Item;
        public const int TurretPrice = 400;

        public const int GridW = 3, GridH = 3, MostCells = GridW * GridH + 2 * BoardKind.MostPiece;
        public const int Hp = OwnTurret.Hp;

        public const int ApGain = 2, ApMax = 4, DrawTenths = 50, LeastAp = OwnTurret.LeastAp;


        public static TurretPartDef[] All { get { return ModRegistry.Now.TurretParts; } }
        public static TurretPartDef Of(string id) { return ModRegistry.Now.TurretPartOf(id); }
    }


    public sealed class TurretPart
    {
        public TurretPartDef Def;
        public Pos[] Cells;

        public int Level;

        public int[] Nodes = new int[4];

        public int Dur = -1;

        public int Lost;

        public int Max { get { return Math.Max(1, Def.DurAt(Level) - Lost); } }
        public int Now { get { return Dur < 0 ? Max : Math.Min(Max, Dur); } }


        public int NodeLevel(int i) { return Def.Nodes == null ? 0 : Math.Max(0, Math.Min(Def.Nodes[i].Max, Nodes[i])); }

        public int Gain(int i) { return Def.Nodes == null ? 0 : NodeLevel(i) * Def.Nodes[i].Step; }

        public bool NodeOpen(int i)
        {
            if (Def.Nodes == null) return false;
            return NodeBefore[i].Length == 0 || Array.Exists(NodeBefore[i], Full);
        }

        public static readonly int[][] NodeBefore = { new int[0], new[] { 0 }, new[] { 0 }, new[] { 1, 2 } };
        private bool Full(int i) { return NodeLevel(i) >= Def.Nodes[i].Max; }


        public bool Touches(TurretPart o, bool corners)
        {
            foreach (Pos a in Cells)
                foreach (Pos b in o.Cells)
                {
                    int dx = Math.Abs(a.X - b.X), dy = Math.Abs(a.Y - b.Y);
                    if (dx + dy == 1 || corners && dx == 1 && dy == 1) return true;
                }
            return false;
        }
    }
}
