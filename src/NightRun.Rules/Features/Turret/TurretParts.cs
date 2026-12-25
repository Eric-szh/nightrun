using System;
using NightRunBuiltIn;

namespace NightRun.Rules
{

    public enum TurretPartKind { Gun, Laser, Speaker, Marker, Plate, Lining, Capacitor, Charger, Saver, Booster }


    public sealed class TurretNode
    {

        public readonly string Text;
        public readonly int Max;

        public readonly int Step;
        internal TurretNode(string text, int max, int step) { Text = "nightrun.turret.node_" + text; Max = max; Step = step; }
    }


    public sealed class TurretPartDef
    {
        public TurretPartKind Kind;

        public string Id;

        public int W, H;

        public int Price;

        public int Ap;

        public string Arm;

        public int Prot, Eff, Dur, Temp;

        public int MaxLevel, DurPerLevel;

        public TurretNode[] Nodes;


        public string Sprite { get { return Id.Replace('.', '_'); } }

        public string Text { get { return "nightrun.item." + Id.Substring("nightrun.".Length); } }
        public bool IsWeapon { get { return Ap > 0; } }
        public bool IsArmor { get { return Dur > 0; } }
        public int DurAt(int level) { return Dur + DurPerLevel * Math.Max(0, Math.Min(MaxLevel, level)); }
    }


    public static class TurretParts
    {

        public const string TurretId = "nightrun.turret";
        public const int TurretPrice = 400;

        public const int GridW = 3, GridH = 3;
        public const int Hp = OwnTurret.Hp;

        public const int ApGain = 2, ApMax = 4, DrawTenths = 50;

        public const int CapacitorAp = 2, CapacitorPerLevel = 1, ChargerAp = 1, SaverAp = 1, LeastAp = 1;

        public const int GunShots = 3, BoostShots = 1;




        internal static readonly int[] PierceCalibers = { 0, 10, 45 };

        public const int LaserRange = 8, LaserDamage = 90, BoostLaserPct = 25;

        public const int CallRange = 4, CallRounds = 1, BoostCallRange = 2;

        public const int MarkRange = 6, MarkHit = 15, MarkCount = 1, BoostMarks = 1;

        public const int ChargerSavePct = 15;

        public static readonly TurretPartDef[] All =
        {
            new TurretPartDef { Kind = TurretPartKind.Gun, Id = "nightrun.tp_gun", W = 2, H = 1, Price = 180, Ap = 2, Arm = "gun",
                Nodes = new[] { new TurretNode("gun_damage", 3, 10), new TurretNode("gun_pierce", 2, 1), new TurretNode("gun_steady", 2, 25), new TurretNode("gun_suppress", 1, 1) } },
            new TurretPartDef { Kind = TurretPartKind.Laser, Id = "nightrun.tp_laser", W = 2, H = 2, Price = 320, Ap = 3, Arm = "laser",
                Nodes = new[] { new TurretNode("laser_damage", 3, 10), new TurretNode("laser_chain", 2, 10), new TurretNode("laser_spare", 1, 1), new TurretNode("laser_burn", 1, 40) } },
            new TurretPartDef { Kind = TurretPartKind.Speaker, Id = "nightrun.tp_speaker", W = 2, H = 1, Price = 140, Ap = 2, Arm = "speaker",
                Nodes = new[] { new TurretNode("speaker_range", 3, 1), new TurretNode("speaker_pain", 2, 10), new TurretNode("speaker_rattle", 2, 10), new TurretNode("speaker_hold", 1, 1) } },
            new TurretPartDef { Kind = TurretPartKind.Marker, Id = "nightrun.tp_marker", W = 1, H = 1, Price = 150, Ap = 1, Arm = "marker",
                Nodes = new[] { new TurretNode("marker_range", 3, 2), new TurretNode("marker_crit", 2, 10), new TurretNode("marker_hit", 1, 10), new TurretNode("marker_back", 1, 1) } },
            new TurretPartDef { Kind = TurretPartKind.Plate, Id = "nightrun.tp_plate", W = 2, H = 1, Price = 110, Prot = 20, Dur = 100, Temp = 10, MaxLevel = 3, DurPerLevel = 20 },
            new TurretPartDef { Kind = TurretPartKind.Lining, Id = "nightrun.tp_lining", W = 1, H = 1, Price = 70, Eff = 15, Dur = 60, Temp = 5, MaxLevel = 3, DurPerLevel = 20 },
            new TurretPartDef { Kind = TurretPartKind.Capacitor, Id = "nightrun.tp_capacitor", W = 1, H = 1, Price = 90, MaxLevel = 3 },
            new TurretPartDef { Kind = TurretPartKind.Charger, Id = "nightrun.tp_charger", W = 1, H = 1, Price = 130, MaxLevel = 2 },
            new TurretPartDef { Kind = TurretPartKind.Saver, Id = "nightrun.tp_saver", W = 1, H = 1, Price = 120, MaxLevel = 1 },
            new TurretPartDef { Kind = TurretPartKind.Booster, Id = "nightrun.tp_booster", W = 1, H = 1, Price = 120, MaxLevel = 1 },
        };

        public static TurretPartDef Of(string id) { return Array.Find(All, d => d.Id == id); }
        public static TurretPartDef Of(TurretPartKind kind) { return Array.Find(All, d => d.Kind == kind); }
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
            return i == 0 || (i == 3 ? Full(1) || Full(2) : Full(0));
        }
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
