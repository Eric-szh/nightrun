namespace NightRun.Rules
{




    internal static class DefenseSheets
    {
        internal static DefenseSheet Of(Battle b, Unit credit, Unit t)
        {
            StatAsk q = Ask(b, credit, t);
            return new DefenseSheet
            {
                Guards = b.GuardReady(t),
                CardCut = -StatLines.Add(Stat.Taken, q),
                FrontPct = Front(q),
                NumbCut = -StatLines.Late(Stat.Taken, q),
                Temp = Battle.TempOf(t),
                Pain = t.Pain,
                PainPct = PainPct(b, t),
                HeavyPain = Battle.IsHeavy(t),
                Feels = t.FeelsPain,
                PainLocked = b.PainLocked(t),
                Numb = b.IsNumb(t),
                ShockImmune = b.JustWoke(t),
                StunProof = !AllyRules.Takes(b, t, AllyFields.Stun),
                KeepAimHurt = t.IsAlly && b.UtilFx(t).AimHoldsHurt,
                BleedOnHurt = b.PerkNoPain && b.IsYou(t),
                Dummy = DummyOf(b, t),
            };
        }


        internal static DummyKind DummyOf(Battle b, Unit t)
        {
            return !b.Dummies ? DummyKind.No : t.IsAlly ? DummyKind.You : t.Gun != null ? DummyKind.GunDummy : DummyKind.No;
        }


        private static StatAsk Ask(Battle b, Unit credit, Unit t) { return new StatAsk(b, Ways.None, t, credit); }


        internal static int FrontPct(Battle b, Unit credit, Unit t) { return Front(Ask(b, credit, t)); }

        private static int Front(in StatAsk q)
        {
            var l = new PctList();
            StatLines.Pcts(Stat.Taken, q, ref l);
            return l.Each(100);
        }


        internal static int Land(Battle b, Unit credit, Unit t, int d)
        {
            StatAsk q = Ask(b, credit, t);
            return AttackMath.Land(d, -StatLines.Add(Stat.Taken, q), Front(q), -StatLines.Late(Stat.Taken, q));
        }


        internal static int CardCut(Battle b, Unit t) { return -StatLines.Add(Stat.Taken, Ask(b, b.Player, t)); }


        internal static PctList PainPct(Battle b, Unit t)
        {
            var l = new PctList();
            StatLines.Pcts(Stat.PainPct, Ask(b, null, t), ref l);
            return l;
        }
    }
}
