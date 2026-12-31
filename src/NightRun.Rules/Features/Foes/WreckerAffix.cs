namespace NightRun.Rules
{



    internal static class WreckerAffix
    {

        internal static StatVal Hurts(in StatAsk q)
        {
            return q.Vs != null && AllyRules.IsFriend(q.Vs) && Battle.HasAffix(q.By, EliteAffix.Wrecker) ? StatVal.Pct(q.Cfg.EliteWreckerPct) : StatVal.Same;
        }
    }
}
