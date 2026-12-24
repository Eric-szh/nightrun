#if !NR_RELEASE
using System;

namespace NightRun.Rules
{

    public sealed partial class LootPlan
    {

        public static string DevBoxesOf(string saved)
        {
            int at = (saved ?? "").LastIndexOf(";" + LedgerKey, StringComparison.Ordinal);
            return at < 0 ? saved : saved.Substring(0, at);
        }


        public void DevCase(Func<int, int> dice) { CaseStep(dice, true); }


        public static int DevMenlu(Route r, string itemId, Rng rng, RulesConfig c)
        {
            return new LootPlan(new LootJob(r, r.SiteId, 0, 0, c, null, 0, null, null, null, null, itemId, null, null, 0, null, null, null)).MenluGoods(itemId, rng);
        }


        public void DevResetPity() { _trip.Guarantee = true; _trip.SawHot = false; _trip.PlannedHot = false; _trip.GuaranteeUsed = false; }
    }
}
#endif
