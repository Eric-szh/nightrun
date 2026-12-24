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

        public int Brace;

        public int BraceHit;

        public int ShotDmg, ShotBleed;


        public bool Known;

        public HandFx Clone() { return (HandFx)MemberwiseClone(); }


        public bool Any
        {
            get
            {
                return Hit != 0 || MeleePct != 0 || BladeDmg != 0 || PainPct != 0 || Cut != 0 || ThornDmg != 0
                    || GunHit != 0 || FocusStep != 0 || Brace != 0 || BraceHit != 0 || ShotDmg != 0;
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
                if (port == HandPort.Neural) f.FocusStep = Half(Lv(c.HandFocusNeural, c.HandFocusNeuralLv, portLv), damaged, c);
                else if (port == HandPort.EmgPlus) f.FocusStep = Half(c.HandFocusEmgPlus, damaged, c);
                else if (port == HandPort.Unspecified) f.GunHit = c.HandHitUnspecified;
                if (armored) { f.Brace = c.HandBrace; f.BraceHit = Lv(0, c.HandBraceHitLv, armorLv); }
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
                && a.GunHit == b.GunHit && a.FocusStep == b.FocusStep && a.Brace == b.Brace && a.BraceHit == b.BraceHit && a.ShotDmg == b.ShotDmg && a.ShotBleed == b.ShotBleed
                && a.Known == b.Known;
        }
    }




    public sealed class HandUse
    {

        public bool Shot;

        public Dictionary<int, int> Aimed = new Dictionary<int, int>();

        public HandUse Clone() { return new HandUse { Shot = Shot, Aimed = new Dictionary<int, int>(Aimed) }; }


        public static int GunHit(Unit u, Unit target, int round, RulesConfig c)
        {
            HandFx f = u != null ? u.UtilityHand : null;
            if (f == null) return 0;
            int n = 0;
            if (f.FocusStep != 0 && target != null && u.HandUse != null) u.HandUse.Aimed.TryGetValue(target.Id, out n);
            return f.GunHit + f.FocusStep * Math.Min(n, c.HandFocusShots) + (u.WalkedRound != round ? f.BraceHit : 0);
        }


        public static void NoteShot(Unit u, IEnumerable<Unit> targets)
        {
            HandFx f = u != null ? u.UtilityHand : null;
            if (f == null || f.FocusStep == 0) return;
            if (u.HandUse == null) u.HandUse = new HandUse();
            var seen = new HashSet<int>();
            foreach (Unit t in targets)
            {
                if (t == null || t.IsAlly || !seen.Add(t.Id)) continue;
                int n;
                u.HandUse.Aimed.TryGetValue(t.Id, out n);
                u.HandUse.Aimed[t.Id] = n + 1;
            }
        }


        public static int Brace(Unit u, int round)
        {
            HandFx f = u != null ? u.UtilityHand : null;
            return f != null && u.WalkedRound != round ? f.Brace : 0;
        }
    }
}
