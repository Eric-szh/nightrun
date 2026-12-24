namespace NightRun.Rules
{

    public enum PainTier { None, Hurt, Severe, Over }





    public static class PainLevels
    {

        public static PainTier Of(int pain, RulesConfig c)
        {
            return pain >= c.PainMax ? PainTier.Over : pain >= c.PainSevereFrom ? PainTier.Severe : pain >= c.PainHurtFrom ? PainTier.Hurt : PainTier.None;
        }


        public static PainTier Of(Unit u, RulesConfig c) { return u == null || !u.FeelsPain ? PainTier.None : Of(u.Pain, c); }
    }
}
