using System;
using System.Collections.Generic;
using NightRunBuiltIn;

namespace NightRun.Rules
{

    public sealed class TurretArm
    {
        public TurretPart Part;
        public int Ap, Boosts;

        public string Button;
    }





    public sealed class TurretBuild
    {

        public int ApGain = TurretParts.ApGain, ApMax = TurretParts.ApMax, DrawTenths = TurretParts.DrawTenths;

        public int Walk;
        public readonly List<TurretArm> Arms = new List<TurretArm>();

        public readonly List<TurretPart> Armor = new List<TurretPart>();


        public static TurretBuild Of(IEnumerable<TurretPart> parts)
        {
            var all = new List<TurretPart>();
            foreach (TurretPart p in parts) if (p != null && p.Def != null && p.Cells != null && p.Cells.Length > 0) all.Add(p);
            all.Sort((a, b) => First(a).CompareTo(First(b)));
            var t = new TurretBuild();
            var count = new Dictionary<TurretPartDef, int>();
            int saved = 0;
            foreach (TurretPart p in all)
            {
                foreach (KeyValuePair<string, int> g in p.Def.GivesOf(p.Level))
                    if (g.Key == TurretPartFields.Most) t.ApMax += g.Value;
                    else if (g.Key == TurretPartFields.Gain) t.ApGain += g.Value;
                    else if (g.Key == TurretPartFields.Move) t.Walk = Math.Max(t.Walk, g.Value);
                    else saved += g.Value;
                if (p.Def.IsArmor) t.Armor.Add(p);
                if (!p.Def.IsWeapon) continue;
                int n;
                count.TryGetValue(p.Def, out n);
                count[p.Def] = ++n;
                t.Arms.Add(new TurretArm
                {
                    Part = p, Button = p.Def.Key + n, Boosts = Beside(all, p, d => d.NextBoost),
                    Ap = Math.Max(TurretParts.LeastAp, p.Def.Ap - Beside(all, p, d => d.NextAp))
                });
            }
            t.DrawTenths = Math.Max(1, TurretParts.DrawTenths * Math.Max(0, 100 - saved) / 100);
            return t;
        }

        private static int First(TurretPart p)
        {
            int at = int.MaxValue;
            foreach (Pos c in p.Cells) at = Math.Min(at, c.Y * 100 + c.X);
            return at;
        }


        private static int Beside(List<TurretPart> all, TurretPart w, Func<TurretPartDef, int> what)
        {
            int n = 0;
            foreach (TurretPart p in all) if (what(p.Def) > 0 && p.Touches(w, p.Level > 0)) n += what(p.Def);
            return n;
        }


        public static int[] DataOf(TurretArm a, RulesConfig c) { return a.Part.Def.Data(a, c); }

        public static AllyText LineOf(TurretArm a, RulesConfig c) { int[] n = DataOf(a, c); return n != null ? a.Part.Def.LineOf(n) : null; }


        public void ArmorShown(RulesConfig c, out int prot, out int eff)
        {
            double f = 0, e = 0;
            foreach (TurretPart p in Armor)
            {
                double part = (double)p.Now / p.Max;
                f += p.Def.Prot * part;
                e += p.Def.Eff * part;
            }
            prot = (int)Math.Floor(f + 1e-6);
            eff = (int)Math.Floor(Math.Min(c.ArmorEffCapPermille / 10.0, e) + 1e-6);
        }





        public Dictionary<string, object> StateOf(int cellTenths, RulesConfig c)
        {
            var d = new Dictionary<string, object>
            {
                { OwnTurret.Cell, Math.Max(0, cellTenths) }, { OwnTurret.Draw, DrawTenths }, { OwnTurret.Gain, ApGain }, { OwnTurret.Most, ApMax }
            };
            foreach (TurretArm a in Arms)
            {
                int[] n = DataOf(a, c);
                if (n == null) continue;
                d[OwnTurret.Has + a.Button] = 1;
                d[OwnTurret.Data + a.Button] = n;
            }
            var armor = new List<int>();
            foreach (TurretPart p in Armor)
                armor.AddRange(new[] { p.Def.Prot, p.Def.Eff, p.Now, p.Max, p.Def.Temp });
            d[OwnTurret.Armor] = armor.ToArray();
            return d;
        }


        public Dictionary<string, object> StatesOf(string marks, int cellTenths, int full, RulesConfig c)
        {
            var d = new Dictionary<string, object> { { StateName, StateOf(cellTenths, c) } };
            Dictionary<string, object> tree = OwnTurret.TreeOf(Upgrades(marks), full, Walk);
            if (tree != null) d[OwnTurret.Tree] = tree;
            return d;
        }

        private static Dictionary<string, object> Upgrades(string marks) { return UpgradeMarks.Parse(marks).Tell(ModRegistry.Now, GunRegistry.BuiltInSource, TurretParts.TurretId); }


        public static int HpMax(string marks) { return TurretParts.Hp + OwnTurret.MoreHp(Upgrades(marks)); }


        public static Action<object, int> Grow { set { OwnTurret.Grow = value; } }


        public StateBag DevBag(int cellTenths, RulesConfig c, string marks = null)
        {
            var bag = new StateBag();
            foreach (KeyValuePair<string, object> k in StatesOf(marks, cellTenths, 1000, c)) ModState.Write(bag, ModRegistry.Now.StateOf("nightrun", k.Key), (Dictionary<string, object>)k.Value);
            return bag;
        }


        public static Func<object, Dictionary<string, object>> FromItem { get { return OwnTurret.FromItem; } set { OwnTurret.FromItem = value; } }
        public static Action<object, int, int[]> ToItem { get { return OwnTurret.ToItem; } set { OwnTurret.ToItem = value; } }


        public const string StateName = OwnTurret.State, AllyName = OwnTurret.Kind;


        public static bool Is(Unit u) { return u.IsAlly && u.Kind == GunRegistry.BuiltInSource + ":" + AllyName; }
    }
}
