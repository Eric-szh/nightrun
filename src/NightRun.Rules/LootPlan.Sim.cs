#if NR_SIM
using System;
using System.Collections.Generic;

namespace NightRun.Rules
{



    public sealed partial class LootPlan
    {
        private int? _givenPoints;
        partial void GivenPoints(ref int points) { if (_givenPoints != null) points = _givenPoints.Value; }


        private static LootPlan Step(Route r, string siteId, int alert, LootTrip trip, RulesConfig c, Func<string, string> rollOther = null)
        {
            var p = new LootPlan(new LootJob(r, siteId, alert, 0, c, () => trip, 0, null, null, () => null, () => null, null, rollOther, null, 0, null, null, (name, step) => step()));
            p._trip = Seen(trip);
            return p;
        }


        private static LootTrip Seen(LootTrip trip) { if (trip != null) trip.PlannedHot = trip.SawHot; return trip; }

        internal static void SimPlan(Route r, string siteId, int alert, LootTrip trip, RulesConfig c, Rng rng, Func<string, string> rollOther, string backpackFind, int? backpackChance)
        {
            if (r != null) Step(r, siteId, alert, trip, c, rollOther).BaseBoxes(rng, backpackFind, backpackChance);
        }

        internal static int SimExtras(Route r, int points, int alert, LootTrip trip, Rng rng, RulesConfig c, Func<string, int> cells, int capacity)
        {
            if (r == null || points <= 0) return 0;
            LootPlan p = Step(r, r.SiteId, alert, trip, c);
            p._givenPoints = points;
            return p.Extras(rng, cells, capacity);
        }

        internal static List<string> SimRoll(SiteLootTable t, int count, int alert, LootTrip trip, bool target, Rng rng, RulesConfig c, List<bool> filler, IEnumerable<string> inBox, int hotItems, int tierPct)
        {
            var ids = new List<string>();
            foreach (BoxItem x in Draw(LootSources.Of(LootSource.Box), new TablePick { Table = t, TierPct = tierPct }, count, alert, Seen(trip), target, rng, c, inBox, hotItems))
            {
                ids.Add(x.Id);
                if (filler != null) filler.Add(x.Filler);
            }
            return ids;
        }

        internal static List<BoxItem> SimRollExtra(SiteLootTable t, int count, int alert, LootTrip trip, List<BoxItem> box, Func<string, int> cells, int capacity, Rng rng, RulesConfig c, out int dropped, int tierPct)
        {
            return ExtraItems(new TablePick { Table = t, TierPct = tierPct }, count, alert, Seen(trip), box, cells, capacity, rng, c, out dropped);
        }

        internal static int SimPartCount(int hundredths, Rng rng) { return PartCount(hundredths, rng); }
        internal static string SimCheaper(SiteLootTable t, LootTier tier, string id, int alert, Rng rng, RulesConfig c, Dictionary<string, int> box) { LootTier at; return Cheaper(t, tier, id, alert, rng, c, box, true, out at); }
        internal static SiteLootTable SimForRun(string goods, int points, RulesConfig c) { return ForRun(SiteLoot.For(goods), points, c); }
        internal static List<KeyValuePair<string, string>> SimSwap(List<BoxItem> box, SiteLootTable t, Rng rng, LootTrip trip, RulesConfig c) { return LuckSwap(box, t, rng, trip, c); }
        internal static List<string> SimExit(SiteLootTable t, string cls, int count, Rng rng, RulesConfig c) { return ExitGoods(t, cls, count, rng, c); }
        internal static List<string> SimRest(Rng rng, RulesConfig c) { return RestGoods(rng, c); }
        internal static List<string> SimBossExtras(string siteId, RulesConfig c, Rng rng) { return BossExtras(siteId, c, rng); }
        internal static bool SimDecode(Route r, string s) { return Decode(r, s, new LootTrip()); }
        internal static void SimResetCabinet(Route r) { ResetCabinet(r); }
        internal static void SimConditions(Route r, Rng rng, RulesConfig c) { if (r != null) { LootPlan p = Step(r, r.SiteId, 0, null, c); p.Conditions(p.Order(), rng); } }
        internal static int SimEmpty(Route r, int luck, Rng rng, RulesConfig c) { return r == null ? 0 : Step(r, r.SiteId, 0, null, c).EmptyBoxes(luck, rng); }
        internal static int SimMenlu(Route r, string itemId, Rng rng, RulesConfig c) { return Step(r, r.SiteId, 0, null, c).MenluGoods(itemId, rng); }
        internal static string SimTonight(Route r, Rng rng, RulesConfig c) { return r == null ? null : Step(r, r.SiteId, 0, null, c).TonightGoods(rng); }
        internal static BoxItem SimConsolation(int gate, Rng rng) { return Step(null, null, 0, null, Placements.Default).Loose(LootSource.Consolation, new LooseAsk { Gate = gate }, rng)[0]; }
    }

    public static partial class BoxLoot
    {
        public static void Plan(Route route, string siteId, int alert, LootTrip trip, RulesConfig c, Rng rng, Func<string, string> rollOther, string backpackFind = null, int? backpackChanceOverride = null)
        { LootPlan.SimPlan(route, siteId, alert, trip, c, rng, rollOther, backpackFind, backpackChanceOverride); }

        public static void AssignConditions(Route route, Rng rng, RulesConfig c) { LootPlan.SimConditions(route, rng, c); }
        public static List<string> BossExtras(string siteId, RulesConfig c, Rng rng) { return LootPlan.SimBossExtras(siteId, c, rng); }
    }

    public static partial class SiteLoot
    {
        public static List<string> Roll(SiteLootTable t, int count, int alert, LootTrip trip, bool coreTarget, Rng rng, RulesConfig c, List<bool> filler = null, IEnumerable<string> inBox = null, int hotItems = -1, int tierPct = 100)
        { return LootPlan.SimRoll(t, count, alert, trip, coreTarget, rng, c, filler, inBox, hotItems, tierPct); }

        public static string Cheaper(SiteLootTable t, LootTier tier, string id, int alert, Rng rng, RulesConfig c, Dictionary<string, int> box = null) { return LootPlan.SimCheaper(t, tier, id, alert, rng, c, box); }
        public static SiteLootTable ForRun(string goods, int points, RulesConfig c) { return LootPlan.SimForRun(goods, points, c); }
        public static List<KeyValuePair<string, string>> LuckSwap(List<BoxItem> box, SiteLootTable t, Rng rng, LootTrip trip, RulesConfig c) { return LootPlan.SimSwap(box, t, rng, trip, c); }
        public static List<string> RollExitGoods(SiteLootTable t, string cls, int count, Rng rng, RulesConfig c) { return LootPlan.SimExit(t, cls, count, rng, c); }
    }

    public static partial class Challenge
    {
        public static int ExtraCount(int points, string siteId, Rng rng, RulesConfig c) { return LootPlan.SimPartCount(ExtraPct(points, siteId, c), rng); }

        public static List<BoxItem> RollExtra(SiteLootTable site, int count, int alert, LootTrip trip, List<BoxItem> box, Func<string, int> cells, int capacity, Rng rng, RulesConfig c, out int dropped, int tierPct = 100)
        { return LootPlan.SimRollExtra(site, count, alert, trip, box, cells, capacity, rng, c, out dropped, tierPct); }

        public static int ApplyBoxes(Route route, int points, int alert, LootTrip trip, Rng rng, RulesConfig c, Func<string, int> cells = null, int capacity = 0)
        { return LootPlan.SimExtras(route, points, alert, trip, rng, c, cells, capacity); }
    }

    public static partial class Tonight { public static string ApplyBoxes(Route r, Rng rng, RulesConfig c = null) { return LootPlan.SimTonight(r, rng, c ?? Placements.Default); } }

    public static partial class Luck { public static int EmptyBoxes(Route route, int luck, Rng rng, RulesConfig c) { return LootPlan.SimEmpty(route, luck, rng, c); } }

    public static partial class Menlu { public static int AddToTargetBoxes(Route route, string itemId, Rng rng, RulesConfig c) { return LootPlan.SimMenlu(route, itemId, rng, c); } }

    public static partial class RestSupplies { public static List<string> Roll(Rng rng, RulesConfig c) { return LootPlan.SimRest(rng, c); } }

    public static partial class Scouting
    {
        public static string Encode(Route route) { return LootPlan.BoxText(route); }
        public static bool Decode(Route route, string s) { return LootPlan.SimDecode(route, s); }
    }

    public static partial class UpperStorage { public static string[] CartonAmmoPool { get { return SiteLoot.CartonAmmoPool; } } }

    public static partial class UpperSecurity
    {
        public static void ResetCabinet(Route r) { LootPlan.SimResetCabinet(r); }

        public static BoxItem PrizeItem(int gate, string prizeId, int pct, int roll, Rng rng)
        { return !string.IsNullOrEmpty(prizeId) && roll < pct ? new BoxItem { Id = prizeId, Tier = (int)LootTier.Jackpot } : LootPlan.SimConsolation(gate, rng); }
    }
}
#endif
