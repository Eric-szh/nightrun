using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class AffixTrip
    {

        public readonly string[] Allies;
        public AffixTrip(string[] allies = null) { Allies = allies ?? new string[0]; }


        public static readonly AffixTrip Bare = new AffixTrip();
    }


    public sealed class EliteAffixDef
    {

        public readonly int Id;

        public readonly string NameKey, DescKey;

        public readonly Func<RulesConfig, object[]> DescArgs;

        public readonly bool Gunner, Melee;

        public readonly Func<AffixTrip, bool> When;

        public readonly Action<Unit> OnMake;

        public EliteAffixDef(int id, string nameKey, string descKey, Func<RulesConfig, object[]> descArgs, bool gunner, bool melee, Func<AffixTrip, bool> when, Action<Unit> onMake)
        {
            Id = id; NameKey = nameKey; DescKey = descKey; DescArgs = descArgs;
            Gunner = gunner; Melee = melee; When = when; OnMake = onMake;
        }
    }





    public static class EliteAffixes
    {
        private static readonly Func<RulesConfig, object[]> Numbers = c => new object[] { c.EliteShieldFrontPct, c.EliteSwiftCells, c.EliteLastStandPct };

        private static readonly EliteAffixDef[] Own =
        {
            Old(EliteAffix.Shield, true, true),
            Old(EliteAffix.Pierce, true, false),
            Old(EliteAffix.Retaliate, false, true),
            Old(EliteAffix.Swift, true, true),
            Old(EliteAffix.Frenzy, true, true),
            Old(EliteAffix.Overwatch, true, true),
            Old(EliteAffix.Cover, true, true, u => u.Shields = true),
            Old(EliteAffix.LastStand, true, true),
            WreckerAffix.Def,
        };


        private static EliteAffixDef Old(EliteAffix a, bool gunner, bool melee, Action<Unit> onMake = null)
        {
            return new EliteAffixDef((int)a, "nightrun.elite.affix." + (int)a, "nightrun.elite.desc." + (int)a, Numbers, gunner, melee, null, onMake);
        }

        private static EliteAffixDef[] _all = Checked(Own);
        public static IList<EliteAffixDef> All { get { return Array.AsReadOnly(_all); } }


        public static EliteAffixDef Of(int id)
        {
            foreach (EliteAffixDef d in _all) if (d.Id == id) return d;
            return null;
        }


        internal static List<EliteAffixDef> Pool(bool gunner, int taken, AffixTrip trip)
        {
            var l = new List<EliteAffixDef>();
            foreach (EliteAffixDef d in _all)
                if ((taken & (1 << d.Id)) == 0 && (gunner ? d.Gunner : d.Melee) && (d.When == null || d.When(trip))) l.Add(d);
            return l;
        }

        private static EliteAffixDef[] Checked(EliteAffixDef[] all)
        {
            var seen = new HashSet<int>();
            foreach (EliteAffixDef d in all)
                if (d.Id < 1 || d.Id > 31 || !seen.Add(d.Id)) throw new InvalidOperationException("精锐词条的编号 " + d.Id + " 重了，或者不在 1 到 31 里");
            return all;
        }

#if !NR_RELEASE

        public static void DevWith(EliteAffixDef more, Action go)
        {
            EliteAffixDef[] was = _all;
            _all = Checked(new List<EliteAffixDef>(was) { more }.ToArray());
            try { go(); }
            finally { _all = was; }
        }
#endif
    }
}
