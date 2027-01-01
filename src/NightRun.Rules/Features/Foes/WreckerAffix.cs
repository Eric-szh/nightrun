namespace NightRun.Rules
{



    internal static class WreckerAffix
    {

        internal static StatVal Hurts(in StatAsk q)
        {
            return q.Vs != null && AllyRules.IsFriend(q.Vs) && Battle.HasAffix(q.By, EliteAffix.Wrecker) ? StatVal.Pct(q.Cfg.EliteWreckerPct) : StatVal.Same;
        }


        internal static string Row(in StatAsk q)
        {
            EliteAffixDef d = Battle.AffixOf(q.By);
            return d.Source == GunRegistry.BuiltInSource ? d.NameKey : ModRow.Of(d.Source, d.NameKey, true);
        }
    }
}
