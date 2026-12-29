using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class PierceRule
    {

        public int People = 1;

        public int Cells = -1, HitLoss = -1;

        public int DamagePct = 100;

        public bool Dodge = true;

        public static void Visit(RecVisitor v, PierceRule p)
        {
            p.People = v.I("People", p.People);
            p.Cells = v.I("Cells", p.Cells);
            p.HitLoss = v.I("HitLoss", p.HitLoss);
            p.DamagePct = v.I("DamagePct", p.DamagePct);
            p.Dodge = v.B("Dodge", p.Dodge);
        }


        internal static PierceRule For(RulesConfig c, bool slot, WeaponSpec gun)
        {
            if (gun == null || gun.Shotgun) return null;
            PierceRule own = gun.GunPierce != null ? gun.GunPierce.Full(c) : null;
            if (!slot) return own;
            PierceRule p = new PierceRule { Dodge = false }.Full(c);
            if (own == null) return p;
            p.People = own.People == 0 ? 0 : Math.Max(p.People, own.People);
            p.Cells = Math.Max(p.Cells, own.Cells);
            p.HitLoss = Math.Min(p.HitLoss, own.HitLoss);
            p.DamagePct = Math.Max(p.DamagePct, own.DamagePct);
            return p;
        }


        public PierceRule Full(RulesConfig c)
        {
            return new PierceRule { People = People, Cells = Cells < 0 ? c.PierceCells : Cells, HitLoss = HitLoss < 0 ? c.PierceHitPenalty : HitLoss, DamagePct = DamagePct, Dodge = Dodge };
        }



        private const int Most = 99;


        internal static object Read(object v, Action<string> why)
        {
            var d = v as Dictionary<string, object>;
            if (d == null) { why("要一张表（Dictionary<string, object>）"); return null; }
            var p = new PierceRule();
            foreach (KeyValuePair<string, object> kv in d)
                switch (kv.Key)
                {
                    case "people": p.People = Num(kv, 0, Most, p.People, why); break;
                    case "cells": p.Cells = Num(kv, 1, Most, p.Cells, why); break;
                    case "hit_loss": p.HitLoss = Num(kv, 0, 100, p.HitLoss, why); break;
                    case "damage_pct": p.DamagePct = Num(kv, 0, GunFields.MaxPct, p.DamagePct, why); break;
                    default: why("没有 " + kv.Key + " 这一项，不看它"); break;
                }
            return p;
        }

        private static int Num(KeyValuePair<string, object> kv, int min, int max, int unset, Action<string> why)
        {
            object n = GunFields.Int(min, max)(kv.Value, s => why(kv.Key + " " + s));
            return n != null ? (int)n : unset;
        }

        internal string Print() { return "p" + People + "," + Cells + "," + HitLoss + "," + DamagePct; }
    }


    public struct PierceStep
    {
        public Unit U;

        public double Odds;

        public int DamagePct;
    }
}
