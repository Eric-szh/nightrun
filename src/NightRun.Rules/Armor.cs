using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class ArmorPiece
    {

        public string Id;

        public int Dur, Max;

        public int Prot;

        public int Eff;

        public int Acc, Dodge;

        public bool Plate;

        public bool Fixable;

        public bool Reinforced;

        public int TempHp;

        public int Temp;

        public int MidTemp;


        public int ByDur(int full)
        {
            return full <= 0 || Dur <= 0 || Max <= 0 ? 0 : (int)(((long)full * Math.Min(Dur, Max) + Max - 1) / Max);
        }


        public void FillTemp()
        {
            Temp = ByDur(TempHp);
            MidTemp = 0;
        }

        public ArmorPiece Clone() { return (ArmorPiece)MemberwiseClone(); }


        public bool Guards { get { return Dur > 0 && Max > 0 && (Prot > 0 || Eff > 0); } }
    }





    public struct ArmorStrike
    {
        public int Pierce;
        public int Tear;
        public bool Ap;

        public static ArmorStrike Of(int pierce, int tear, bool ap)
        {
            return new ArmorStrike { Pierce = Math.Max(0, Math.Min(100, pierce)), Tear = Math.Max(0, tear), Ap = ap };
        }
    }





    public sealed class ArmorKit
    {

        public ArmorPiece[] Pieces = new ArmorPiece[0];

        public static ArmorKit Of(ArmorPiece[] src)
        {
            if (src == null || src.Length == 0) return null;
            var k = new ArmorKit { Pieces = new ArmorPiece[src.Length] };
            for (int i = 0; i < src.Length; i++) k.Pieces[i] = src[i].Clone();
            return k;
        }


        internal static void Wear(Unit u, ArmorPiece[] worn, RulesConfig c)
        {
            u.Kit = Of(worn);
            if (u.Kit != null) u.Kit.FillTemp();
            u.ArmorWeight = u.Kit != null ? u.Kit.Weight(c) : ArmorWeight.None;
        }

        public ArmorKit Clone() { return Of(Pieces); }


        public ArmorPiece[] CopyPieces()
        {
            var a = new ArmorPiece[Pieces.Length];
            for (int i = 0; i < a.Length; i++) a[i] = Pieces[i].Clone();
            return a;
        }

        public int Dur { get { int s = 0; foreach (var p in Pieces) s += Math.Max(0, p.Dur); return s; } }
        public int Max { get { int s = 0; foreach (var p in Pieces) s += Math.Max(0, p.Max); return s; } }

        public int Temp { get { int s = 0; foreach (var p in Pieces) s += Math.Max(0, p.Temp) + Math.Max(0, p.MidTemp); return s; } }

        public int MidTemp { get { int s = 0; foreach (var p in Pieces) s += Math.Max(0, p.MidTemp); return s; } }




        public void FillMediumTemp(RulesConfig c)
        {
            foreach (var p in Pieces) p.MidTemp = 0;
            if (Weight(c) != ArmorWeight.Medium) return;
            ArmorPiece src = null;
            foreach (var p in Pieces) if (p.Plate && p.Dodge < 0) { src = p; break; }
            if (src == null) src = Freshest(p => p.Reinforced);
            if (src == null) src = Freshest(p => p.Dodge < 0);
            if (src != null) src.MidTemp = src.ByDur(c.ArmorMediumTemp);
        }


        public static int MediumTempOf(ArmorPiece[] kit, int index, RulesConfig c)
        {
            ArmorKit k = Of(kit);
            if (k == null || index < 0 || index >= k.Pieces.Length) return 0;
            k.FillMediumTemp(c);
            return k.Pieces[index].MidTemp;
        }

        private ArmorPiece Freshest(Func<ArmorPiece, bool> ok)
        {
            ArmorPiece best = null;
            foreach (var p in Pieces)
            {
                if (!ok(p) || p.Max <= 0) continue;
                if (best == null || (long)Math.Min(p.Dur, p.Max) * best.Max > (long)Math.Min(best.Dur, best.Max) * p.Max) best = p;
            }
            return best;
        }

        public void FillTemp() { foreach (var p in Pieces) p.FillTemp(); }





        public int SoakTemp(int dmg)
        {
            if (dmg <= 0) return 0;
            int left = dmg;
            foreach (bool plates in new[] { true, false })
                foreach (var p in Pieces)
                {
                    if (left <= 0) break;
                    if (p.Plate != plates || p.Temp <= 0) continue;
                    int take = Math.Min(left, p.Temp);
                    p.Temp -= take;
                    left -= take;
                }
            foreach (var p in Pieces)
            {
                if (left <= 0) break;
                int take = Math.Min(left, Math.Max(0, p.MidTemp));
                p.MidTemp -= take;
                left -= take;
            }
            return dmg - left;
        }


        public int LinerDur { get { int s = 0; foreach (var p in Pieces) if (ArmorDefs.IsLining(p.Id)) s += Math.Max(0, p.Dur); return s; } }



        public int SoakPain(int pain)
        {
            int left = Math.Max(0, pain);
            foreach (var p in Pieces)
            {
                if (left <= 0) break;
                if (!ArmorDefs.IsLining(p.Id) || p.Dur <= 0) continue;
                int take = Math.Min(left, p.Dur);
                p.Dur -= take;
                left -= take;
            }
            return Math.Max(0, pain) - left;
        }


        public int AccSum { get { int s = 0; foreach (var p in Pieces) s += Math.Min(0, p.Acc); return s; } }

        public int DodgeSum { get { int s = 0; foreach (var p in Pieces) s += Math.Min(0, p.Dodge); return s; } }

        public bool Guards { get { foreach (var p in Pieces) if (p.Guards) return true; return false; } }


        public ArmorWeight Weight(RulesConfig c)
        {
            int d = DodgeSum;
            if (d <= c.ArmorHeavyAt) return ArmorWeight.Heavy;
            if (d <= c.ArmorMediumAt) return ArmorWeight.Medium;
            foreach (var p in Pieces) if (p.Reinforced) return ArmorWeight.Medium;
            return ArmorWeight.None;
        }





        public DamageCalc Absorb(DamageCalc raw, int pierce, RulesConfig c)
        {
            DamageCalc guard, eff, after;
            return Absorb(raw, pierce, c, out guard, out eff, out after);
        }


        internal DamageCalc Absorb(DamageCalc raw, int pierce, RulesConfig c, out DamageCalc guard, out DamageCalc eff, out DamageCalc after)
        {
            guard = eff = DamageCalc.Of(0);
            after = raw;
            pierce = Math.Max(0, Math.Min(100, pierce));
            if (pierce >= 100) return raw;
            long pn = 0, pd = 1, en = 0, ed = 1;
            foreach (var p in Pieces)
            {
                if (!p.Guards) continue;
                int dur = Math.Min(p.Dur, p.Max);
                if (p.Prot > 0) AddFrac(ref pn, ref pd, (long)p.Prot * dur, p.Max);
                if (p.Eff > 0) AddFrac(ref en, ref ed, (long)p.Eff * dur, p.Max);
            }
            if (en * 1 > (long)c.ArmorEffCapPermille * ed) { en = c.ArmorEffCapPermille; ed = 1; }
            int keep = 100 - pierce;
            DamageCalc d = raw;
            guard = new DamageCalc { Num = pn * keep, Den = pd * 100 };
            eff = new DamageCalc { Num = en * keep, Den = ed * 1000 };
            if (pn > 0) d = d.SubFrac(pn * keep, pd * 100);
            after = d;
            if (en > 0) d = d.Mul(1000L * ed * 100 - en * keep, 1000L * ed * 100);
            return d;
        }


        internal static void Show(ArmorKit kit, int raw, int pierce, RulesConfig c, out double guard, out double eff, out double after)
        {
            DamageCalc g, e, a;
            (kit ?? new ArmorKit()).Absorb(DamageCalc.Of(raw), pierce, c, out g, out e, out a);
            guard = (double)g.Num / g.Den; eff = (double)e.Num / e.Den; after = (double)a.Num / a.Den;
        }





        public int Tear(int tear)
        {
            if (tear <= 0) return 0;
            int left = tear;
            foreach (bool plates in new[] { true, false })
                foreach (var p in Pieces)
                {
                    if (left <= 0) break;
                    if (p.Plate != plates || p.Dur <= 0 || !(p.Prot > 0 || p.Eff > 0)) continue;
                    int take = Math.Min(left, p.Dur);
                    p.Dur -= take;
                    left -= take;
                }
            return tear - left;
        }

        private static void AddFrac(ref long n, ref long d, long an, long ad)
        {
            if (ad <= 0) return;
            n = n * ad + an * d;
            d = d * ad;
            long g = Gcd(n, d);
            if (g > 1) { n /= g; d /= g; }
        }

        private static long Gcd(long a, long b)
        {
            a = Math.Abs(a); b = Math.Abs(b);
            while (b != 0) { long t = a % b; a = b; b = t; }
            return a == 0 ? 1 : a;
        }
    }






    public sealed class ArmorItemDef
    {
        public string Id;

        public string Sprite;
        public int Dur, Eff, Prot, Acc, Dodge;
        public bool Plate, Carrier;

        public int MedW, MedH;

        public int TempHp;
    }





    public static class ArmorDefs
    {

        public const string Lining = "nightrun.lining", VanillaLining = "armor_lining";


        public static bool IsLining(string id) { return id == Lining || id == VanillaLining; }


        public static int FabricPct(int durability, int maxDurability)
        {
            if (maxDurability <= 0 || durability >= maxDurability) return 100;
            if (durability <= 0) return 0;
            return Math.Max(1, (int)((long)durability * 100 / maxDurability));
        }





        public static int FabricRepaired(int now, int max, int pct)
        {
            return Math.Min(max, now + (max * Math.Max(0, Math.Min(100, pct)) + 99) / 100);
        }

        public const string PlateLight = "nightrun.plate_light", PlateStandard = "nightrun.plate_standard", PlateSpecial = "nightrun.plate_special",
            PlateHeavy = "nightrun.plate_heavy", PlateOld = "nightrun.plate_old";
        public const string Vest = "nightrun.plate_carrier";
        public const string FirstAidVest = Abilities.FirstAidVestId;


        public static readonly ArmorItemDef[] Own =
        {
            new ArmorItemDef { Id = Lining, Sprite = "nightrun_armor_lining", Dur = 100, Eff = 4, TempHp = 10 },
            new ArmorItemDef { Id = PlateLight, Sprite = "nightrun_plate_light", Dur = 80, Eff = 10, Acc = -2, Dodge = -2, Plate = true, TempHp = 10 },
            new ArmorItemDef { Id = PlateStandard, Sprite = "nightrun_plate_standard", Dur = 100, Eff = 15, Acc = -5, Dodge = -5, Plate = true, TempHp = 15 },
            new ArmorItemDef { Id = PlateSpecial, Sprite = "nightrun_plate_special", Dur = 125, Eff = 18, Prot = 1, Acc = -2, Dodge = -3, Plate = true, TempHp = 15 },
            new ArmorItemDef { Id = PlateHeavy, Sprite = "nightrun_plate_heavy", Dur = 150, Eff = 20, Prot = 3, Acc = -6, Dodge = -8, Plate = true, TempHp = 20 },
            new ArmorItemDef { Id = PlateOld, Sprite = "nightrun_plate_old", Dur = 65, Eff = 30, Prot = 3, Acc = -6, Dodge = -6, Plate = true, TempHp = 10 },
            new ArmorItemDef { Id = Vest, Sprite = "nightrun_plate_carrier", Dur = 80, Eff = 8, Carrier = true, TempHp = 10 },


            new ArmorItemDef { Id = FirstAidVest, Sprite = "nightrun_first_aid_vest", Dur = 60, Eff = 6, TempHp = 5, MedW = 3, MedH = 2 },
        };


        public const int RatGuardValue = 120, HeadscarfValue = 65;

        public const int VanillaLiningValue = 60;

        public const int ZeroValuePct = 10;


        public static int FullValue(string id)
        {
            if (id == VanillaLining) return VanillaLiningValue;
            if (id == Abilities.RatGuardId) return RatGuardValue;
            if (id == Repute.HeadscarfId) return HeadscarfValue;
            return OwnDef(id) != null ? Math.Max(0, SiteLoot.Price(id)) : 0;
        }





        public static int WornValue(int full, int now, int max)
        {
            if (max <= 0) return full;
            long left = Math.Max(0, Math.Min(now, max)), zero = ZeroValuePct;
            return (int)((full * (zero * max + (100 - zero) * left) + 50L * max) / (100L * max));
        }


        public static ArmorItemDef OwnDef(string id)
        {
            if (id == null) return null;
            foreach (ArmorItemDef d in Own) if (d.Id == id) return d;
            return null;
        }


        public const int OtherTempHp = 10;


        public static int TempHpOf(string id, RulesConfig c)
        {
            if (id == Abilities.RatGuardId) return c.RatGuardTemp;
            ArmorItemDef d = OwnDef(id == VanillaLining ? Lining : id);
            return d != null ? d.TempHp : OtherTempHp;
        }


        public static bool IsOwnPlate(string id) { ArmorItemDef d = OwnDef(id); return d != null && d.Plate; }

        private struct Raw { public int Dur, Eff, Prot, Acc, Dodge; public bool Plate; }

        private static readonly Dictionary<string, Raw> Table = BuildTable();

        private static Dictionary<string, Raw> BuildTable()
        {
            var t = new Dictionary<string, Raw> { { VanillaLining, new Raw { Dur = 100, Eff = 4 } } };
            foreach (ArmorItemDef d in Own) t[d.Id] = new Raw { Dur = d.Dur, Eff = d.Eff, Prot = d.Prot, Acc = d.Acc, Dodge = d.Dodge, Plate = d.Plate };
            return t;
        }


        public static ArmorPiece FromVanilla(string id, int dur, int max, int effPct, int prot, int acc, int dodge, bool plate, RulesConfig c)
        {
            max = Math.Max(1, max);

            int guarded = id == Abilities.RatGuardId ? c.RatGuardProt : Math.Max(0, prot) * c.ArmorProtScale;
            return new ArmorPiece
            {
                Id = id, Max = max, Dur = Math.Max(0, Math.Min(max, dur)),
                Prot = guarded, Eff = Math.Max(0, effPct) * c.ArmorEffScale, TempHp = TempHpOf(id, c),
                Acc = Math.Min(0, acc), Dodge = Math.Min(0, dodge), Plate = plate, Fixable = IsLining(id),
            };
        }


        public static ArmorPiece New(string id, RulesConfig c)
        {
            Raw r;
            if (id == null || !Table.TryGetValue(id, out r)) return null;
            return FromVanilla(id, r.Dur, r.Dur, r.Eff, r.Prot, r.Acc, r.Dodge, r.Plate, c);
        }




        public static ArmorStrike StrikeOf(WeaponSpec w, AmmoKind rounds, RulesConfig c)
        {
            if (w == null) return MeleeClassStrike(WeaponClass.Unarmed, c);
            bool ap = rounds == AmmoKind.Piercing;
            if (!w.IsGun) return ArmorStrike.Of(w.Pierce, w.Tear, false);
            int cal = w.StatsCaliber;
            int pierce = CaliberPierce(cal, c) + c.Class(w.Kind).ArmorPierce;
            if (ap) pierce += PiercingBonus(w.Caliber, cal, w.Shotgun, c);
            int tear = CeilPct(CaliberTear(cal, c), c.Class(w.Kind).ArmorTearPct);
            if (ap) tear = CeilPct(tear, c.ArmorTearApPct);
            return ArmorStrike.Of(pierce, tear, ap);
        }



        private static int PiercingBonus(int caliber, int stats, bool shotgun, RulesConfig c)
        {
            return Calibers.IsGrenade(caliber) ? c.ArmorPierceApGrenade : shotgun || stats == 12 ? c.ArmorPierceApShot : c.ArmorPierceAp;
        }


        public static int PierceOfAmmo(int caliber, RulesConfig c)
        {
            int stats = Calibers.StatsOf(caliber);
            return ArmorStrike.Of(CaliberPierce(stats, c) + PiercingBonus(caliber, stats, false, c), 0, true).Pierce;
        }


        public static int PierceShown(WeaponSpec w, AmmoKind k, RulesConfig c)
        {
            if (w == null || !w.IsGun) return PierceOfAmmo(10, c);
            return Calibers.IsGrenade(w.Caliber) ? GrenadeStrike(k == AmmoKind.Piercing, c).Pierce : StrikeOf(w, k, c).Pierce;
        }


        public static ArmorStrike MeleeClassStrike(WeaponClass cls, RulesConfig c)
        {
            if (cls == WeaponClass.Blade || cls == WeaponClass.HeavyBlade) return ArmorStrike.Of(c.MeleePierceBlade, c.MeleeTearBlade, false);
            if (cls == WeaponClass.Blunt || cls == WeaponClass.Shock) return ArmorStrike.Of(c.MeleePierceBlunt, c.MeleeTearBlunt, false);
            return ArmorStrike.Of(0, c.MeleeTearUnarmed, false);
        }


        public static ArmorStrike GrenadeStrike(bool ap, RulesConfig c)
        {
            int tear = ap ? CeilPct(c.ArmorTearGrenade, c.ArmorTearApPct) : c.ArmorTearGrenade;
            return ArmorStrike.Of(ap ? c.ArmorPierceApGrenade : 0, tear, ap);
        }


        public static int CaliberPierce(int stats, RulesConfig c)
        {
            if (stats == 45 || stats == Calibers.MagnumCaliber) return c.ArmorPierce45;
            if (stats == 762 || Calibers.IsMid(stats)) return c.ArmorPierceRifleAmmo;
            if (stats == 50) return c.ArmorPierceHeavy;
            return 0;
        }


        public static int CaliberTear(int stats, RulesConfig c)
        {
            switch (stats)
            {
                case 22: return c.ArmorTear22;
                case 45: return c.ArmorTear45;
                case 12: return c.ArmorTear12;
                case 762: return c.ArmorTear762;
                case 50: return c.ArmorTearHeavy;
                case 40: return c.ArmorTearGrenade;
            }
            if (stats == Calibers.MagnumCaliber) return c.ArmorTear45;
            if (Calibers.IsMid(stats)) return c.ArmorTearMid;
            return c.ArmorTear10;
        }

        private static int CeilPct(int x, int pct) { return x <= 0 ? 0 : (int)(((long)x * Math.Max(0, pct) + 99) / 100); }
    }
}
