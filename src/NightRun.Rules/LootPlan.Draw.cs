using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed partial class LootPlan
    {

        private const int RepeatScale = 1024;







        private static List<BoxItem> Draw(LootRule rule, TablePick p, int count, int alert, LootTrip trip, bool target, Rng rng, RulesConfig c, IEnumerable<string> inBox, int hotItems)
        {
            var got = new List<BoxItem>();
            SiteLootTable t = p.Table;
            if (t == null) return got;
            if (trip == null) trip = new LootTrip();
            if (hotItems < 0) hotItems = target ? c.CoreHotItems(t.Id) : 0;
            bool gated = rule.Yes(rule.Gated);
            if (rule.Yes(rule.Searched)) trip.Searched++;
            var box = new Dictionary<string, int>();
            if (inBox != null) foreach (string s in inBox) if (s != null) Count(box, s);
            int fillers = 0;
            for (int i = 0; i < count; i++)
            {
                LootTier tier;
                bool pity = false, sure = false;
                if (target && trip.Guarantee && !trip.PlannedHot && t.TierTotal(LootTier.Hot) > 0)
                {
                    tier = LootTier.Hot;
                    trip.GuaranteeUsed = true;
                    pity = sure = true;
                }
                else
                {
                    int[] ch = SiteLoot.TierChances(alert, trip.LuckPct, trip.Jackpots < c.LootJackpotPerTrip, c, t.Id, trip.PlayerLuck, trip.ValuePct, p.TierPct);
                    int x = rng.Next(10000);


                    bool floorHot = i < hotItems && t.TierTotal(LootTier.Hot) > 0;
                    if (x < ch[4] && !floorHot)
                    {
                        string j = t.PickJunk(rng);
                        if (j != null) got.Add(MakeItem(t, j, false));
                        continue;
                    }
                    x -= ch[4];
                    int k = 0;
                    while (k < 3 && x >= ch[k]) { x -= ch[k]; k++; }
                    tier = (LootTier)k;
                    tier = Stocked(t, tier);
                    if (floorHot && tier < LootTier.Hot) tier = LootTier.Hot;
                    sure = floorHot;
                }
                string id = PickFor(t, tier, rng, trip, box, c, gated);
                if (id == null) continue;
                if (tier >= LootTier.Hot) { trip.PlannedHot = true; if (rule.Yes(rule.Saw)) trip.SawHot = true; }
                if (tier == LootTier.Jackpot) trip.Jackpots++;
                Count(trip.Seen, id);

                LootTier at = tier;
                string put = pity ? id : Cheaper(t, tier, id, alert, rng, c, box, gated, out at);
                if (pity) at = tier;
                Count(box, put);
                if (put != id) fillers++;
                got.Add(new BoxItem { Id = Resolve(put, rng), Tier = (int)at, Fixed = sure });
            }

            for (int i = 0; i < fillers && !LootGone.Has(SiteLoot.JunkId); i++) got.Add(MakeItem(t, SiteLoot.JunkId, true));
            return got;
        }





        private static LootTier Stocked(SiteLootTable t, LootTier tier)
        {
            while (tier > LootTier.Common && t.TierTotal(tier) <= 0) tier--;
            while (tier < LootTier.Jackpot && t.TierTotal(tier) <= 0) tier++;
            return tier;
        }

        private static BoxItem MakeItem(SiteLootTable t, string id, bool filler) { return new BoxItem { Id = id, Tier = Math.Max(0, t.TierOf(id)), Filler = filler }; }

        private static void Count(Dictionary<string, int> d, string id) { int n; d.TryGetValue(id, out n); d[id] = n + 1; }







        private static string PickFor(SiteLootTable t, LootTier tier, Rng rng, LootTrip trip, Dictionary<string, int> box, RulesConfig c, bool gated)
        {
            IList<KeyValuePair<string, int>> list = t.Tier(tier);
            if (list.Count == 0) return null;
            var w = new int[list.Count];
            bool touched = false;
            int total = 0;
            for (int i = 0; i < list.Count; i++)
            {
                string key = list[i].Key;
                int v = list[i].Value * RepeatScale, n, had;
                if (!SiteLoot.RepeatExempt.Contains(key) && trip.Seen.TryGetValue(key, out n))
                    for (int k = 0; k < n && v > 0; k++) v = v * Math.Max(0, c.LootRepeatPct) / 100;
                if (c.LootBoxSameMax > 0 && box != null && box.TryGetValue(key, out had) && had >= c.LootBoxSameMax) v = 0;
                if (gated && !OwnGuns.Allowed(key, c)) v = 0;
                if (v != list[i].Value * RepeatScale) touched = true;
                w[i] = v;
                total += v;
            }
            if (!touched) return t.Pick(tier, rng);
            if (total <= 0)
            {
                for (int i = 0; i < list.Count; i++) total += w[i] = gated && !OwnGuns.Allowed(list[i].Key, c) ? 0 : list[i].Value;
                if (total <= 0) return null;
            }
            int x = rng.Next(total);
            for (int i = 0; i < list.Count; i++)
            {
                x -= w[i];
                if (x < 0) return list[i].Key;
            }
            return list[list.Count - 1].Key;
        }









        private static string Cheaper(SiteLootTable t, LootTier tier, string id, int alert, Rng rng, RulesConfig c, Dictionary<string, int> box, bool gated, out LootTier at)
        {
            at = tier;
            if (alert <= 0 || t == null || id == null) return id;
            int price = SiteLoot.Price(id);
            if (price <= 0) return id;
            int cap = SiteLoot.CapOf(price, alert, c);
            Func<string, bool> skip = k => gated && !OwnGuns.Allowed(k, c) || (c.LootBoxSameMax > 0 && box != null && box.TryGetValue(k, out int h) && h >= c.LootBoxSameMax);
            LootTier found;
            int best = SiteLoot.Find(t, tier, id, cap, out found, skip);
            if (best < 0)
            {


                found = LootTier.Common;
                best = SiteLoot.CheapestCommon(t, id, skip);
                if (best < 0 || best >= price) return id;
            }
            int total = 0;
            foreach (KeyValuePair<string, int> e in t.Tier(found)) if (e.Key != id && !SiteLoot.NoSwap(e.Key) && SiteLoot.Price(e.Key) == best && !skip(e.Key)) total += e.Value;
            int x = rng.Next(total);
            foreach (KeyValuePair<string, int> e in t.Tier(found))
            {
                if (e.Key == id || SiteLoot.NoSwap(e.Key) || SiteLoot.Price(e.Key) != best || skip(e.Key)) continue;
                x -= e.Value;
                if (x < 0) { at = found; return e.Key; }
            }
            return id;
        }


        private static string Resolve(string id, Rng rng)
        {
            string[] g;
            if (id == null || !SiteLoot.Groups.TryGetValue(id, out g)) return id;
            g = LootGone.Keep(g);
            if (g.Length == 0) return id;
            return g[rng.Next(g.Length)];
        }





        private static List<KeyValuePair<string, string>> LuckSwap(List<BoxItem> box, SiteLootTable t, Rng rng, LootTrip trip, RulesConfig c)
        {
            var done = new List<KeyValuePair<string, string>>();
            if (box == null || t == null) return done;
            if (trip == null) trip = new LootTrip();
            LootRule rule = LootSources.Of(LootSource.LuckSwap);
            bool gated = rule.Yes(rule.Gated);
            var inBox = new Dictionary<string, int>();
            foreach (BoxItem b in box) Count(inBox, b.Id);
            foreach (BoxItem b in box)
            {
                if (b.Tier != (int)LootTier.Common || b.Foreign || b.Filler || b.Kept != null || b.ChallengeKind == 1) continue;
                if (t.IsJunk(b.Id) || t.TierOf(b.Id) != (int)LootTier.Common) continue;
                if (!rng.Percent(c.LuxurySwapPct)) continue;
                string id = PickFor(t, LootTier.Good, rng, trip, inBox, c, gated);
                if (id == null) continue;
                Count(inBox, id);
                Count(trip.Seen, id);
                string put = Resolve(id, rng);
                done.Add(new KeyValuePair<string, string>(b.Id, put));
                b.Id = put; b.Tier = (int)LootTier.Good; b.Units = 0; b.Condition = 0; b.Purity = 0;
            }
            return done;
        }







        private static List<string> ExitGoods(SiteLootTable t, string cls, int count, Rng rng, RulesConfig c)
        {
            var got = new List<string>();
            SiteLootTable f = SiteLoot.ForClass(t, cls);
            if (f == null || count <= 0) return got;
            LootRule rule = LootSources.Of(LootSource.Exit);
            var p = new TablePick { Table = f, Row = f.Id, TierPct = 100 };
            for (int tries = 0; got.Count < count && tries < count * 20; tries++)
            {
                List<BoxItem> one = Draw(rule, p, 1, 0, new LootTrip(), false, rng, c, null, -1);
                if (one.Count == 1 && !f.IsJunk(one[0].Id)) got.Add(one[0].Id);
            }
            return got;
        }


        private static List<string> RestGoods(Rng rng, RulesConfig c)
        {
            var list = new List<string>();
            string[] kinds = LootGone.Keep(RestSupplies.Bandages);
            for (int i = 0; i < c.RestBandage && kinds.Length > 0; i++) list.Add(kinds[rng.Next(kinds.Length)]);
            return list;
        }


        private static BoxItem OneHot(LootRule rule, SiteLootTable t, Rng rng, RulesConfig c)
        {
            LootTier tier = Stocked(t, LootTier.Hot);
            string id = PickFor(t, tier, rng, new LootTrip(), null, c, rule.Yes(rule.Gated));
            if (id == null) throw new InvalidOperationException("头奖箱没中时要放的抢手货表是空的：" + t.Id);
            return new BoxItem { Id = id, Tier = (int)tier };
        }


        private List<BoxItem> OneOf(LootRule rule, SiteLootTable t, LootTier tier, Rng rng)
        {
            bool gated = rule.Yes(rule.Gated);
            tier = Stocked(t, tier);
            string id = PickFor(t, tier, rng, _trip, null, _c, gated);
            if (id == null) return new List<BoxItem>();
            if (tier == LootTier.Jackpot) _trip.Jackpots++;
            Count(_trip.Seen, id);
            LootTier at;
            string put = Cheaper(t, tier, id, _alert, rng, _c, null, gated, out at);
            return new List<BoxItem> { new BoxItem { Id = Resolve(put, rng), Tier = (int)at } };
        }



        private const ulong LockedSalt = 0x10C6ED1AUL, RuinSalt = 0x5A11E7B0C3UL;

        private Rng LayerRng(ulong salt, RouteNode n, int box, int layer) { return new Rng((_job.BoxSeed ^ salt) + (ulong)((n.Id * 64 + box) * 4 + layer) * 0x9E3779B97F4A7C15UL); }




        public List<BoxItem> LockedLayer(RouteNode n, int box, LockLayer l, int layer)
        {
            var rng = LayerRng(LockedSalt, n, box, layer);
            var condRng = new Rng(rng.State ^ ConditionSalt);
            var pureRng = new Rng(rng.State ^ PuritySalt);
            LootRule rule = LootSources.Of(LootSource.LockedBox);
            TablePick p = Pick(LootSource.LockedBox, n, 0);
            var got = new List<BoxItem>();
            if (p.Table != null)
            {
                var trip = new LootTrip();
                got.AddRange(Draw(rule, p, l.Goods[0], _alert, trip, false, rng, _c, null, 0));
                var had = new Dictionary<string, int>();
                foreach (BoxItem x in got) Count(had, x.Id);
                for (int k = 1; k < l.Goods.Length; k++)
                {
                    LootTier tier = Stocked(p.Table, (LootTier)(k - 1));
                    for (int i = 0; i < l.Goods[k]; i++)
                    {
                        string id = PickFor(p.Table, tier, rng, trip, had, _c, rule.Yes(rule.Gated));
                        if (id == null) continue;
                        Count(had, id);
                        got.Add(new BoxItem { Id = Resolve(id, rng), Tier = (int)tier, Fixed = true });
                    }
                }
            }
            foreach (string id in l.Items) if (!LootGone.Has(id)) got.Add(new BoxItem { Id = id, Fixed = true });
            if (rule.Condition == LootCell.Yes) Conditions(got, condRng, _c);
            if (rule.Purity == LootCell.Yes && SitePurity) Purity(got, pureRng, _c);
            return got;
        }


        public List<BoxItem> Ruin(RouteNode n, int box, int layer, List<BoxItem> goods, int pct)
        {
            var rng = LayerRng(RuinSalt, n, box, layer);
            var gone = new List<BoxItem>();
            for (int left = (goods.Count * pct + 99) / 100; left > 0; left--)
            {
                int i = rng.Next(goods.Count);
                gone.Add(goods[i]);
                goods.RemoveAt(i);
            }
            return gone;
        }


        public static string CartonAmmo(Func<int, int> dice, RulesConfig c)
        {
            LootRule rule = LootSources.Of(LootSource.Carton);
            string[] pool = Array.FindAll(SiteLoot.CartonAmmoPool, id => !LootGone.Has(id) && (!rule.Yes(rule.Gated) || OwnGuns.Allowed(id, c)));
            return pool[dice(pool.Length)];
        }
    }
}
