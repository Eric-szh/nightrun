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
        public readonly List<TurretArm> Arms = new List<TurretArm>();

        public readonly List<TurretPart> Armor = new List<TurretPart>();


        public static TurretBuild Of(IEnumerable<TurretPart> parts)
        {
            var all = new List<TurretPart>();
            foreach (TurretPart p in parts) if (p != null && p.Def != null && p.Cells != null && p.Cells.Length > 0) all.Add(p);
            all.Sort((a, b) => First(a).CompareTo(First(b)));
            var t = new TurretBuild();
            var count = new Dictionary<TurretPartKind, int>();
            int saved = 0;
            foreach (TurretPart p in all)
            {
                if (p.Def.Kind == TurretPartKind.Capacitor) t.ApMax += TurretParts.CapacitorAp + TurretParts.CapacitorPerLevel * p.Level;
                if (p.Def.Kind == TurretPartKind.Charger) { t.ApGain += TurretParts.ChargerAp; saved += TurretParts.ChargerSavePct * p.Level; }
                if (p.Def.IsArmor) t.Armor.Add(p);
                if (!p.Def.IsWeapon) continue;
                int n;
                count.TryGetValue(p.Def.Kind, out n);
                count[p.Def.Kind] = ++n;
                t.Arms.Add(new TurretArm
                {
                    Part = p, Button = p.Def.Arm + n, Boosts = Beside(all, p, TurretPartKind.Booster),
                    Ap = Math.Max(TurretParts.LeastAp, p.Def.Ap - Beside(all, p, TurretPartKind.Saver) * TurretParts.SaverAp)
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


        private static int Beside(List<TurretPart> all, TurretPart w, TurretPartKind kind)
        {
            int n = 0;
            foreach (TurretPart p in all) if (p.Def.Kind == kind && p.Touches(w, p.Level > 0)) n++;
            return n;
        }


        public static int ShotsOf(TurretArm a) { return TurretParts.GunShots + TurretParts.BoostShots * a.Boosts; }
        public static int DamageOf(TurretArm a, RulesConfig c)
        {
            CaliberStats s;
            Calibers.Builtin(OwnTurret.GunCaliber, c, out s);
            return More(s.Damage, a.Part.Gain(0));
        }

        public const int GunReach = OwnTurret.GunReach;

        public static int LaserDamageOf(TurretArm a) { return More(TurretParts.LaserDamage, a.Part.Gain(0) + TurretParts.BoostLaserPct * a.Boosts); }

        public static int CallRangeOf(TurretArm a) { return TurretParts.CallRange + a.Part.Gain(0) + TurretParts.BoostCallRange * a.Boosts; }
        public static int MarkRangeOf(TurretArm a) { return TurretParts.MarkRange + a.Part.Gain(0); }

        public static int CallRoundsOf(TurretArm a) { return TurretParts.CallRounds + a.Part.Gain(3); }

        public static int MarkHitOf(TurretArm a) { return TurretParts.MarkHit + a.Part.Gain(2); }
        public static int MarksOf(TurretArm a) { return TurretParts.MarkCount + TurretParts.BoostMarks * a.Boosts; }


        private static int More(int n, int pct) { return (n * (100 + pct) + 99) / 100; }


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
                if (!OwnTurret.Knows(a.Button)) continue;
                d[OwnTurret.Has + a.Button] = 1;
                d[OwnTurret.Data + a.Button] = Numbers(a, c);
            }
            var armor = new List<int>();
            foreach (TurretPart p in Armor)
                armor.AddRange(new[] { p.Def.Prot, p.Def.Eff, p.Now, p.Max, p.Def.Temp });
            d[OwnTurret.Armor] = armor.ToArray();
            return d;
        }


        public StateBag DevBag(int cellTenths, RulesConfig c)
        {
            var bag = new StateBag();
            ModState.Write(bag, ModRegistry.Now.StateOf("nightrun", StateName), StateOf(cellTenths, c));
            return bag;
        }


        public static Func<object, Dictionary<string, object>> FromItem { get { return OwnTurret.FromItem; } set { OwnTurret.FromItem = value; } }
        public static Action<object, int, int[]> ToItem { get { return OwnTurret.ToItem; } set { OwnTurret.ToItem = value; } }


        public const string StateName = OwnTurret.State, AllyName = OwnTurret.Kind;

        private static int[] Numbers(TurretArm a, RulesConfig c)
        {
            switch (a.Part.Def.Kind)
            {
                case TurretPartKind.Gun:
                    int recoil = 100 - a.Part.Gain(2), ap = TurretParts.PierceCalibers[a.Part.NodeLevel(1)];
                    return new[] { a.Ap, ShotsOf(a), DamageOf(a, c), recoil, a.Part.Gain(3), ap, ap == 0 ? recoil : SameKick(ap, recoil, c) };
                case TurretPartKind.Laser: return new[] { a.Ap, LaserDamageOf(a), TurretParts.LaserRange, a.Part.Gain(1), a.Part.Gain(2), a.Part.Gain(3) };
                case TurretPartKind.Speaker: return new[] { a.Ap, CallRangeOf(a), CallRoundsOf(a), a.Part.Gain(1), a.Part.Gain(2) };
                case TurretPartKind.Marker: return new[] { a.Ap, MarkRangeOf(a), MarksOf(a), MarkHitOf(a), a.Part.Gain(1), a.Part.Gain(3) };
                default: return new[] { a.Ap };
            }
        }


        private static int SameKick(int caliber, int pct, RulesConfig c)
        {
            int own = Weapons.RecoilWaterFor(c, OwnTurret.GunCaliber), his = Weapons.RecoilWaterFor(c, caliber);
            return (own * pct + his - 1) / his;
        }
    }
}
