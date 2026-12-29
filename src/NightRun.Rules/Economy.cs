using System.Collections.Generic;

namespace NightRun.Rules
{



    public static class Economy
    {





        public static int RefDaily(double day, RulesConfig c)
        {
            int[] d = c.RefCurveDays, v = c.RefCurveDaily;
            if (d == null || v == null || d.Length == 0 || d.Length != v.Length) return 0;
            if (day <= d[0]) return v[0];
            for (int i = 1; i < d.Length; i++)
                if (day <= d[i]) return (int)System.Math.Round(v[i - 1] + (v[i] - v[i - 1]) * (day - d[i - 1]) / (d[i] - d[i - 1]));
            return v[v.Length - 1];
        }


        public static void SiteRef(string siteId, RulesConfig c, out int from, out int to, out int pct)
        {
            SiteDef site = Sites.ById(siteId);
            if (site == null) { from = c.RefDayScavFrom; to = c.RefDayScavTo; pct = c.TargetScavPct; return; }
            from = site.Ref.From.Of(c); to = site.Ref.To.Of(c); pct = site.Ref.TargetPct.Of(c);
        }


        public static int SiteTarget(string siteId, double day, RulesConfig c)
        {
            int from, to, pct;
            SiteRef(siteId, c, out from, out to, out pct);
            return RefDaily(day, c) * pct / 100;
        }

        public static int InsuranceFee(long carriedValue, bool wildFavorite, bool wildBadSide, RulesConfig c)
        {
            long fee = carriedValue / c.InsuranceValueDivisor + c.InsuranceBaseFee;
            if (wildFavorite) fee = fee * 50 / 100;
            else if (wildBadSide) fee = fee * 150 / 100;
            return fee < 1 ? 1 : (int)fee;
        }


        public static int DifficultyFee(int fee, RunDifficulty d, RulesConfig c)
        {
            int pct = d == RunDifficulty.Master ? c.InsuranceMasterPct : d == RunDifficulty.Expert ? c.InsuranceExpertPct : 100;
            int cut = fee * pct / 100;
            return cut < 1 ? 1 : cut;
        }







        public static Dictionary<string, int> Reputation(IEnumerable<Incident> incidents, RulesConfig c)
        {
            var d = new Dictionary<string, int>();
            int targetSecurity = 0;
            foreach (Incident i in incidents)
            {
                if (EnemyDefs.Of(i.UnitKind).NoRep) continue;
                if (i.Identity == Identity.Target)
                {
                    if (i.Kind == IncidentKind.Killed) continue;
                    if (Battle.IsCartel(i.UnitKind) && !EnemyDefs.Of(i.UnitKind).RepByIdentity) continue;

                    if (Enemies.GivesSecurityRep(i.UnitKind)) targetSecurity += c.RepTargetSecurity;
                    else Add(d, Factions.Lower, c.RepTargetLower);
                    continue;
                }
                string f = i.Identity == Identity.Bystander ? Factions.Lower : (i.FactionId ?? Factions.Lower);
                switch (i.Kind)
                {
                    case IncidentKind.KnockedOut: Add(d, f, c.RepKnockedOut); break;
                    case IncidentKind.FledHurt: Add(d, f, (int)System.Math.Round(c.RepKnockedOut / 2.0, System.MidpointRounding.AwayFromZero)); break;
                    case IncidentKind.RescuedPlain: Add(d, f, c.RepRescued); break;
                    case IncidentKind.RescuedGood: Add(d, f, c.RepRescuedGood); break;
                    case IncidentKind.Killed:
                        Add(d, f, i.Identity == Identity.Faction && f == Factions.Security ? c.RepKilledCop : c.RepKilled);
                        if (i.Identity == Identity.Bystander) Add(d, Factions.Security, c.RepBystanderKilledSecurity);
                        break;
                }
            }
            if (targetSecurity != 0) Add(d, Factions.Security, targetSecurity);
            return d;
        }





        public static int ThiefHeads(IEnumerable<Incident> incidents)
        {
            int n = 0;
            foreach (Incident i in incidents)
                if (i.Identity == Identity.Target && Enemies.IsThief(i.UnitKind) && i.Kind != IncidentKind.Killed) n++;
            return n;
        }


        public static int ThiefKilled(IEnumerable<Incident> incidents)
        {
            int n = 0;
            foreach (Incident i in incidents)
                if (i.Identity == Identity.Target && Enemies.IsThief(i.UnitKind) && i.Kind == IncidentKind.Killed) n++;
            return n;
        }


        public static int MercDown(IEnumerable<Incident> incidents)
        {
            int n = 0;
            foreach (Incident i in incidents)
                if (Merc.Is(i.UnitKind) && EnemyDefs.Of(i.UnitKind).Theirs == null && (i.Kind == IncidentKind.Killed || i.Kind == IncidentKind.KnockedOut)) n++;
            return n;
        }







        public static int ThiefBounty(IEnumerable<Incident> incidents, RulesConfig c, out int heads)
        {
            heads = ThiefHeads(incidents);

            int total = 0;
            foreach (Incident i in incidents)
                if (i.Identity == Identity.Target && Enemies.IsThief(i.UnitKind) && i.Kind != IncidentKind.Killed)
                    total += c.ThiefBountyPerHead * (i.BountyPct <= 0 ? 100 : i.BountyPct) / 100;
            return total;
        }






        public static int Theft(long value, bool spotted, bool seen, RulesConfig c)
        {
            if (value <= 0 || c.RepTheftValuePer <= 0) return 0;
            if (!spotted && !seen) return 0;
            long n = (value + c.RepTheftValuePer - 1) / c.RepTheftValuePer;
            if (n > c.RepTheftMax) n = c.RepTheftMax;
            if (seen) n *= c.RepTheftSeenMultiplier;
            return -(int)n;
        }

        private static void Add(Dictionary<string, int> d, string key, int v)
        {
            int cur;
            d.TryGetValue(key, out cur);
            d[key] = cur + v;
        }





        public static int CurrentAlert(int stored, int storedDay, int today, RulesConfig c)
        {
            int passed = today > storedDay ? today - storedDay : 0;
            int now = stored - (c.AlertDecayDays > 0 ? passed / c.AlertDecayDays : 0);
            return now < 0 ? 0 : now > c.AlertMax ? c.AlertMax : now;
        }




        public static int AlertRecordDay(int storedDay, int today)
        {
            return storedDay > today ? storedDay : today;
        }


        public static int AlertAfterVisit(int current, RulesConfig c)
        {
            return current + 1 > c.AlertMax ? c.AlertMax : current + 1;
        }





        public static int LootCount(int baseCount, int alert, Rng rng, RulesConfig c)
        {
            return baseCount;
        }







        public static int WoundPoints(bool lightInjury, bool heavyInjury, RulesConfig c)
        {
            return (lightInjury ? c.WoundLight : 0) + (heavyInjury ? c.WoundHeavy : 0);
        }





        public static int WoundPoints(bool lightInjury, bool heavyInjury, bool kitKept, RulesConfig c)
        {
            if (kitKept && heavyInjury) { heavyInjury = false; lightInjury = true; }
            return WoundPoints(lightInjury, heavyInjury, c);
        }






        public static bool KitKept(bool ownKit, bool foundKit, bool down, bool insured)
        {
            if (!down) return ownKit || foundKit;
            return insured && ownKit;
        }
    }
}
