namespace NightRun.Rules
{

    public enum HandPort { Unspecified, Emg, EmgPlus, Neural }


    public enum HandMaterial { Aluminum, Carbon, Gold }





    public sealed class HandFx
    {

        public int Hit;

        public int Cut;

        public int BladeDmg;

        public int BladeBleed;

        public bool Known;

        public HandFx Clone() { return (HandFx)MemberwiseClone(); }


        public int Score { get { return Hit + Cut * 2 + BladeDmg; } }


        public bool Any { get { return Hit != 0 || Cut != 0 || BladeDmg != 0; } }


        public static HandFx From(HandPort port, bool armored, bool bladed, HandMaterial mat, bool damaged, RulesConfig c)
        {
            var f = new HandFx();
            bool carbon = mat == HandMaterial.Carbon;
            switch (port)
            {
                case HandPort.Neural: f.Hit = Half(c.HandHitNeural, damaged, c); break;
                case HandPort.EmgPlus: f.Hit = Half(c.HandHitEmgPlus, damaged, c); break;
                case HandPort.Unspecified: f.Hit = c.HandHitUnspecified; break;
                default: f.Hit = 0; break;
            }
            if (armored) f.Cut = Half(carbon ? c.HandCutCarbon : c.HandCut, damaged, c);
            if (bladed)
            {
                f.BladeDmg = Half(carbon ? c.HandBladeDmgCarbon : c.HandBladeDmg, damaged, c);
                f.BladeBleed = Half(c.HandBladeBleed, damaged, c);
            }
            return f;
        }

        private static int Half(int v, bool damaged, RulesConfig c) { return damaged ? v * c.HandDamagedPct / 100 : v; }


        public static bool Same(HandFx a, HandFx b)
        {
            if (a == null || b == null) return a == b;
            return a.Hit == b.Hit && a.Cut == b.Cut && a.BladeDmg == b.BladeDmg && a.BladeBleed == b.BladeBleed && a.Known == b.Known;
        }


        public static HandFx Better(HandFx a, HandFx b)
        {
            if (a == null) return b;
            if (b == null) return a;
            return b.Score > a.Score ? b : a;
        }
    }
}
