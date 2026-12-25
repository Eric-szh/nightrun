namespace NightRun.Rules
{




    internal static class WreckerAffix
    {

        internal const int Id = 9;

        internal static readonly EliteAffixDef Def = new EliteAffixDef(Id, "nightrun.elite.affix.9", "nightrun.elite.desc.9",
            c => new object[] { c.EliteWreckerPct - 100 }, gunner: true, melee: true, when: trip => trip.Allies.Length > 0, onMake: null);


        internal static StatVal Hurts(in StatAsk q)
        {
            return q.Vs != null && AllyRules.IsFriend(q.Vs) && Battle.HasAffix(q.By, (EliteAffix)Id) ? StatVal.Pct(q.Cfg.EliteWreckerPct) : StatVal.Same;
        }
    }
}
