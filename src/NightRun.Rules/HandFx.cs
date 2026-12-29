using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum HandPort { Unspecified, Emg, EmgPlus, Neural }


    public enum HandMaterial { Aluminum, Carbon, Gold }


    public struct HandShotOdds
    {
        public int Chance, Base, RangeCut, CoverCut, Other, CritPermille, Damage;
        public List<StatRow> Rows;
        public bool Sneak;
    }






    public sealed class HandFx
    {


        public int Hit;

        public int MeleePct;

        public int BladeDmg, BladeBleed;


        public int PainPct;

        public int Cut;

        public int ThornDmg, ThornBleed;


        public int GunHit;

        public int FocusStep;

        public int FocusCrit;

        public bool WatchFree;

        public int WatchEase;

        public int ShotDmg, ShotBleed;


        public bool Known;

        public HandFx Clone() { return (HandFx)MemberwiseClone(); }


        public bool Any
        {
            get
            {
                return Hit != 0 || MeleePct != 0 || BladeDmg != 0 || PainPct != 0 || Cut != 0 || ThornDmg != 0
                    || GunHit != 0 || FocusStep != 0 || FocusCrit != 0 || WatchFree || ShotDmg != 0;
            }
        }


        public static HandFx From(HandPort port, bool armored, bool bladed, HandMaterial mat, bool damaged, RulesConfig c,
            int portLv = 0, int armorLv = 0, int bladeLv = 0)
        {
            var f = new HandFx();
            if (mat == HandMaterial.Carbon)
            {
                if (port == HandPort.Neural) f.Hit = Half(Lv(c.HandHitNeural, c.HandHitNeuralLv, portLv), damaged, c);
                else if (port == HandPort.EmgPlus) f.Hit = Half(c.HandHitEmgPlus, damaged, c);
                else if (port == HandPort.Unspecified) f.Hit = c.HandHitUnspecified;
                if (armored) f.MeleePct = Half(Lv(c.HandMeleePct, c.HandMeleePctLv, armorLv), damaged, c);
                if (bladed) { f.BladeDmg = Half(Lv(c.HandBladeDmg, c.HandBladeDmgLv, bladeLv), damaged, c); f.BladeBleed = Half(c.HandBladeBleed, damaged, c); }
            }
            else if (mat == HandMaterial.Aluminum)
            {
                if (port == HandPort.Neural) f.PainPct = -Half(Lv(c.HandPainNeural, c.HandPainNeuralLv, portLv), damaged, c);
                else if (port == HandPort.EmgPlus) f.PainPct = -Half(c.HandPainEmgPlus, damaged, c);
                else if (port == HandPort.Unspecified) f.PainPct = c.HandPainUnspecified;
                if (armored) f.Cut = Half(Lv(c.HandCut, c.HandCutLv, armorLv), damaged, c);
                if (bladed) { f.ThornDmg = Half(Lv(c.HandThornDmg, c.HandThornDmgLv, bladeLv), damaged, c); f.ThornBleed = Half(c.HandThornBleed, damaged, c); }
            }
            else
            {
                if (port == HandPort.Neural)
                {
                    f.FocusStep = Half(Lv(c.HandFocusNeural, c.HandFocusNeuralLv, portLv), damaged, c);
                    f.FocusCrit = Half(Lv(c.HandFocusCritNeural, c.HandFocusCritNeuralLv, portLv), damaged, c);
                }
                else if (port == HandPort.EmgPlus) { f.FocusStep = Half(c.HandFocusEmgPlus, damaged, c); f.FocusCrit = Half(c.HandFocusCritEmgPlus, damaged, c); }
                else if (port == HandPort.Unspecified) f.GunHit = c.HandHitUnspecified;
                if (armored) { f.WatchFree = true; f.WatchEase = Lv(0, c.HandWatchEaseLv, armorLv); }
                if (bladed) { f.ShotDmg = Half(Lv(c.HandShotDmg, c.HandShotDmgLv, bladeLv), damaged, c); f.ShotBleed = Half(c.HandShotBleed, damaged, c); }
            }
            return f;
        }


        private static int Lv(int vanilla, int[] levels, int lv) { return lv <= 0 ? vanilla : levels[Math.Min(lv, levels.Length) - 1]; }

        private static int Half(int v, bool damaged, RulesConfig c) { return damaged ? v * c.HandDamagedPct / 100 : v; }


        public static bool Same(HandFx a, HandFx b)
        {
            if (a == null || b == null) return a == b;
            return a.Hit == b.Hit && a.MeleePct == b.MeleePct && a.BladeDmg == b.BladeDmg && a.BladeBleed == b.BladeBleed
                && a.PainPct == b.PainPct && a.Cut == b.Cut && a.ThornDmg == b.ThornDmg && a.ThornBleed == b.ThornBleed
                && a.GunHit == b.GunHit && a.FocusStep == b.FocusStep && a.FocusCrit == b.FocusCrit && a.WatchFree == b.WatchFree && a.WatchEase == b.WatchEase && a.ShotDmg == b.ShotDmg && a.ShotBleed == b.ShotBleed
                && a.Known == b.Known;
        }
    }




    public sealed class HandUse
    {

        public int BladeIn;

        public List<int> Last = new List<int>();
        public int Layers;

        public bool FreeWatch;

        public HandUse Clone() { return new HandUse { BladeIn = BladeIn, Last = new List<int>(Last), Layers = Layers, FreeWatch = FreeWatch }; }


        private bool AnyStanding(Battle b)
        {
            foreach (int id in Last)
            {
                Unit t = b.Find(id);
                if (t != null && !t.Down && !t.Surrendered) return true;
            }
            return false;
        }


        private int Halved() { return (Layers + 1) / 2; }


        public static int Showing(Battle b, Unit u)
        {
            HandUse h = u != null ? u.HandUse : null;
            if (h == null || h.Layers == 0) return 0;
            return h.AnyStanding(b) ? h.Layers : h.Halved();
        }


        public static int LayersOn(Battle b, Unit u, Unit target)
        {
            HandUse h = u != null ? u.HandUse : null;
            if (h == null || h.Layers == 0 || target == null) return 0;
            if (h.AnyStanding(b)) return h.Last.Contains(target.Id) ? h.Layers : 0;
            return h.Halved();
        }


        public static int FocusHit(HandFx f, int layers) { return f == null ? 0 : f.FocusStep * layers; }
        public static int FocusCrit(HandFx f, int layers) { return f == null ? 0 : f.FocusCrit * layers; }


        public static int GunHit(Battle b, Unit u, Unit target)
        {
            HandFx f = u != null ? u.UtilityHand : null;
            if (f == null) return 0;
            return f.GunHit + (f.FocusStep != 0 ? FocusHit(f, LayersOn(b, u, target)) : 0);
        }


        public static int GunCrit(Battle b, Unit u, Unit target)
        {
            HandFx f = u != null ? u.UtilityHand : null;
            return f == null || f.FocusCrit == 0 ? 0 : FocusCrit(f, LayersOn(b, u, target)) * 10;
        }





        public static void NoteShot(Battle b, Unit u, IEnumerable<Unit> targets)
        {
            HandFx f = u != null ? u.UtilityHand : null;
            if (f == null || f.FocusStep == 0) return;
            var ids = new List<int>();
            foreach (Unit t in targets)
                if (t != null && !t.IsAlly && !ids.Contains(t.Id)) ids.Add(t.Id);
            if (ids.Count == 0) return;
            if (u.HandUse == null) u.HandUse = new HandUse();
            HandUse h = u.HandUse;
            bool same = false;
            foreach (int id in ids) if (h.Last.Contains(id)) { same = true; break; }
            int had = same ? h.Layers : h.AnyStanding(b) ? 0 : h.Halved();
            h.Layers = had + 1;
            h.Last = ids;
        }


        internal static void AsIfShot(Battle b, Unit u, IEnumerable<Unit> targets, Action ask)
        {
            HandUse was = u.HandUse;
            if (was != null) u.HandUse = was.Clone();
            NoteShot(b, u, targets);
            try { ask(); }
            finally { u.HandUse = was; }
        }


        public static bool BladeAway(Battle b, Unit u)
        {
            HandUse h = u != null ? u.HandUse : null;
            if (h == null || h.BladeIn == 0) return false;
            Unit t = b.Find(h.BladeIn);
            return t != null && StuckIn(t);
        }

        private static bool StuckIn(Unit t) { return !t.Surrendered && (!t.Down || t.Escaped); }


        public static bool BladeCameBack(Unit u, Unit t)
        {
            return u.HandUse != null && u.HandUse.BladeIn == t.Id && !t.Surrendered && !StuckIn(t);
        }
    }
}
