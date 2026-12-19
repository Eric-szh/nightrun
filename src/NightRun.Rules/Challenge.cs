using System;
using System.Collections.Generic;
using System.Linq;

namespace NightRun.Rules
{

    public enum RunDifficulty { Normal = 0, Expert = 1, Master = 2 }













    public static class Challenge
    {
        public const string Crowded = "crowded", Armed = "armed", Lookout = "lookout", Tough = "tough", Fierce = "fierce", NoInsure = "noinsure", Light = "light",
            Armor = "armor", Meds = "meds", Wound = "wound", Fast = "fast", First = "first",

            Firepower = "firepower", Expert = "expert", Master = "master";





        public sealed class Def
        {
            public string Key;
            public string[] Sites;
            public int MaxLevel = 1;
            public int Pts;
            public bool IsDifficulty;
        }


        public static readonly Def[] All =
        {

            new Def { Key = Crowded, MaxLevel = 3 },

            new Def { Key = Armed, Sites = new[] { NightRun.Rules.Sites.ScavId, NightRun.Rules.Sites.DenId } },

            new Def { Key = Lookout, Sites = new[] { NightRun.Rules.Sites.ScavId, NightRun.Rules.Sites.DenId } },
            new Def { Key = Tough, MaxLevel = 5 },
            new Def { Key = Fierce, MaxLevel = 5 },
            new Def { Key = NoInsure },
            new Def { Key = Light },
            new Def { Key = Armor },
            new Def { Key = Meds, MaxLevel = 3 },
            new Def { Key = Wound },
            new Def { Key = Fast },
            new Def { Key = First },

            new Def { Key = Firepower, MaxLevel = 2, Sites = new[] { NightRun.Rules.Sites.ScavId, NightRun.Rules.Sites.DenId, NightRun.Rules.Sites.CartelId } },

            new Def { Key = Expert, Pts = 3, IsDifficulty = true },
            new Def { Key = Master, Pts = 5, IsDifficulty = true },
        };


        public static RunDifficulty DifficultyOf(IEnumerable<string> keys)
        {
            if (Has(keys, Master)) return RunDifficulty.Master;
            if (Has(keys, Expert)) return RunDifficulty.Expert;
            return RunDifficulty.Normal;
        }





        public static List<KeyValuePair<string, int>> Bundle(RunDifficulty d, string siteId)
        {
            var list = new List<KeyValuePair<string, int>>();
            if (d == RunDifficulty.Normal) return list;
            int lv = d == RunDifficulty.Master ? 2 : 1;
            list.Add(new KeyValuePair<string, int>(Tough, lv));
            list.Add(new KeyValuePair<string, int>(Fierce, lv));
            if (At(Firepower, siteId)) list.Add(new KeyValuePair<string, int>(Firepower, lv));
            if (siteId == NightRun.Rules.Sites.ScavId) list.Add(new KeyValuePair<string, int>(Lookout, 1));
            return list;
        }


        public static int LockedLevel(IEnumerable<string> keys, string key, string siteId)
        {
            foreach (var kv in Bundle(DifficultyOf(keys), siteId)) if (kv.Key == key) return kv.Value;
            return 0;
        }


        public static List<string> WithBundle(IEnumerable<string> keys, string siteId)
        {
            List<string> list = Parse(keys == null ? "" : string.Join(",", keys));
            foreach (var kv in Bundle(DifficultyOf(list), siteId))
                if (Level(list, kv.Key) < kv.Value) list = WithLevel(list, kv.Key, kv.Value);
            return list;
        }

        public static Def Of(string key)
        {
            foreach (Def d in All) if (d.Key == key) return d;
            return null;
        }


        public static bool At(Def d, string siteId)
        {
            if (d == null) return false;
            if (d.Sites == null) return true;
            foreach (string s in d.Sites) if (s == siteId) return true;
            return false;
        }

        public static bool At(string key, string siteId) { return At(Of(KeyOf(key)), siteId); }


        public static int Points(string key, RulesConfig c)
        {
            key = KeyOf(key);
            for (int i = 0; i < All.Length; i++)
                if (All[i].Key == key)
                    return All[i].Pts > 0 ? All[i].Pts : c.ChallengePoints != null && i < c.ChallengePoints.Length ? Math.Max(0, c.ChallengePoints[i]) : 1;
            return 0;
        }




        public static int MaxPoints(string siteId, RulesConfig c)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native)
            {
                int outcome = default;
                if (!NRD.HiveMaximum.Allow(siteId, c, ref outcome)) return outcome;
            }
#endif
            int n = 0;
            foreach (Def d in All) if (At(d, siteId) && !d.IsDifficulty) n += Points(d.Key, c) * d.MaxLevel;
            return n;
        }




        public static int NextCap(int cap, int points, int max, int step) { return points >= cap ? Math.Min(max, Math.Max(cap + step, points)) : cap; }


        public static int RewardBasis(Route r, string siteId, RulesConfig c) { return r == null ? 0 : Math.Min(Total(r.Challenge, siteId, c), r.ChallengeCap); }




        public static string KeyOf(string entry)
        {
            if (entry == null) return null;
            int i = entry.IndexOf(':');
            return (i < 0 ? entry : entry.Substring(0, i)).Trim().ToLowerInvariant();
        }


        public static int LevelOf(string entry)
        {
            if (entry == null) return 0;
            int i = entry.IndexOf(':'), n;
            if (i < 0) return 1;
            return int.TryParse(entry.Substring(i + 1).Trim(), out n) ? n : 1;
        }

        private static string EntryOf(string key, int level) { return level <= 1 ? key : key + ":" + level; }





        public static List<string> Parse(string s)
        {
            var got = new Dictionary<string, int>();
            if (!string.IsNullOrEmpty(s))
                foreach (string part in s.Split(','))
                {
                    string k = KeyOf(part);
                    Def d = Of(k);
                    if (d == null) continue;
                    int lv = Math.Max(1, Math.Min(d.MaxLevel, LevelOf(part)));
                    int had;
                    if (!got.TryGetValue(k, out had) || lv > had) got[k] = lv;
                }
            var list = new List<string>();
            if (got.ContainsKey(Master)) got.Remove(Expert);
            foreach (Def d in All) { int lv; if (got.TryGetValue(d.Key, out lv)) list.Add(EntryOf(d.Key, lv)); }
            return list;
        }




        public static List<string> ParseOld(string s)
        {
            List<string> list = Parse(s);
            return Has(list, Master) ? WithLevel(list, First, 0) : list;
        }

        public static string Encode(IEnumerable<string> keys) { return keys == null ? "" : string.Join(",", Parse(string.Join(",", keys))); }





        public static readonly string[] NeedLookoutInCamp = { Armed, Tough, Fierce, Meds, Armor, Wound, NoInsure, Light, Firepower };





        public static string ArmedChars(string siteId) { return siteId == Sites.ScavId ? "sw" : Tonight.Melee; }

        public static bool NeedsLookout(string key, string siteId) { return siteId == Sites.ScavId && Array.IndexOf(NeedLookoutInCamp, KeyOf(key)) >= 0; }


        public static List<string> Effective(IEnumerable<string> keys, string siteId)
        {
            var list = new List<string>();
            if (keys == null) return list;
            List<string> parsed = WithBundle(keys, siteId);
            bool lookout = Has(parsed, Lookout);
            foreach (string e in parsed) if (At(e, siteId) && (lookout || !NeedsLookout(e, siteId))) list.Add(e);
            return list;
        }






        public static List<string> Effective(IEnumerable<string> keys, string siteId, bool cleared)
        {
            return cleared ? Effective(keys, siteId) : new List<string>();
        }


        public static int Level(IEnumerable<string> keys, string key)
        {
            int best = 0;
            if (keys == null) return 0;
            foreach (string e in keys) if (KeyOf(e) == key) best = Math.Max(best, Math.Max(1, LevelOf(e)));
            return best;
        }

        public static bool Has(IEnumerable<string> keys, string key) { return Level(keys, key) > 0; }


        public static List<string> WithLevel(IEnumerable<string> keys, string key, int level)
        {
            var list = new List<string>();
            if (keys != null) foreach (string e in keys) if (KeyOf(e) != key) list.Add(e);
            Def d = Of(key);
            if (d != null && level > 0) list.Add(EntryOf(key, Math.Min(d.MaxLevel, level)));
            return Parse(string.Join(",", list));
        }


        public static int Total(IEnumerable<string> keys, string siteId, RulesConfig c)
        {
            int n = 0;
            foreach (string e in Effective(keys, siteId)) n += Points(e, c) * LevelOf(e);
            return n;
        }





        public static int ExtraPct(int points, string siteId, RulesConfig c)
        {
            return points <= 0 ? 0 : Math.Max(0, RewardPoints100(points, c) * c.ChallengeExtraPct(siteId) / 100);
        }






        public static int RewardPoints100(int points, RulesConfig c)
        {
            if (points <= 0 || c.ChallengeRewardCap100 <= 0 || c.ChallengeRewardK100 <= 0) return 0;
            return (int)Math.Round(c.ChallengeRewardCap100 * (1.0 - Math.Exp(-points * 100.0 / c.ChallengeRewardK100)), MidpointRounding.AwayFromZero);
        }


        public static double ExtraMean(int points, string siteId, RulesConfig c) { return ExtraPct(points, siteId, c) / 100.0; }


        public static int HealPct(int level, RulesConfig c) { return 100 - Math.Max(0, Math.Min(c.ChallengeHealCutMax, level * c.ChallengeHealCutPct)); }


        public static bool InsuranceBlocked(IEnumerable<string> keys) { return Has(keys, NoInsure); }






        public static bool LightBlocks(IEnumerable<string> keys, int handsFilled, bool heldIsWeapon)
        {
            return Has(keys, Light) && (handsFilled > 1 || handsFilled == 1 && !heldIsWeapon);
        }


        public static bool LightLetsPick(int handsFilled, bool isWeapon) { return handsFilled == 0 && isWeapon; }


        public static bool LightLocks(IEnumerable<string> routeChallenge) { return Has(routeChallenge, Light); }











        public static void Apply(Route r, IEnumerable<string> keys, SiteDef site, RulesConfig c)
        {
            if (r == null) return;
            r.Challenge.Clear();
            r.ChallengeWary = false;
            r.ChallengeHpPct = 100;
            r.ChallengeDamagePct = 100;
            r.ChallengeHitBonus = 0;
            r.ChallengeHealPct = 100;
            r.ChallengeMoveBonus = 0;
            r.ChallengeEnemyFirst = false;
            r.Difficulty = RunDifficulty.Normal;
            r.ChallengeFirepower = 0;
            foreach (RouteNode n in r.Nodes) n.NoTrade = false;
            r.Challenge.AddRange(Effective(keys, r.SiteId));
            r.Difficulty = DifficultyOf(r.Challenge);
            if (r.Challenge.Count == 0) return;
            List<RouteNode> order = Tonight.Order(r);
            bool rats = r.SiteId == Sites.RatId;
            List<RouteNode> ratOrder = Tonight.RatOrder(r, site, order);
            int crowd = c.ChallengeCrowd * Level(r.Challenge, Crowded);
            if (crowd > 0)
            {
                if (rats) Tonight.Spread(ratOrder, crowd, (n, g) => true, n => { n.Extra++; n.TonightRats++; });
                else Tonight.Spread(order, crowd, (n, g) => true, n => n.TonightExtra++);
            }
            if (Has(r.Challenge, Armed))
            {
                string melee = ArmedChars(r.SiteId);
                Tonight.Spread(order, c.ChallengeArmed, (n, g) => Tonight.Count(n.Layout, melee) - n.TonightToGun > g, n => n.TonightToGun++);
            }
            if (Has(r.Challenge, Armor))
                Tonight.Spread(rats ? ratOrder : order, c.ChallengeArmored,
                    (n, g) => Tonight.Count(n.Layout, Tonight.People) + n.TonightExtra + (rats ? n.Layout.Reinforcements + n.Extra : 0) - n.TonightFewer > g,
                    n => n.ChallengeArmored++);
            r.ChallengeWary = Has(r.Challenge, Lookout);
            if (r.ChallengeWary) foreach (RouteNode n in r.Nodes) n.NoTrade = n.Kind == RoomKind.Trade;
            r.ChallengeHpPct = 100 + c.ChallengeHpPct * Level(r.Challenge, Tough);
            r.ChallengeDamagePct = 100 + c.ChallengeDamagePct * Level(r.Challenge, Fierce);
            r.ChallengeHitBonus = c.ChallengeHitPct * Level(r.Challenge, Fierce);
            r.ChallengeHealPct = HealPct(Level(r.Challenge, Meds), c);
            r.ChallengeMoveBonus = Has(r.Challenge, Fast) ? c.ChallengeMoveBonus : 0;
            r.ChallengeEnemyFirst = Has(r.Challenge, First);
            r.ChallengeFirepower = Level(r.Challenge, Firepower);
        }





        public static void Setup(Route r, RouteNode n, RoomSetup s)
        {
            if (r == null || s == null) return;
            s.Difficulty = r.Difficulty;
            s.SiteId = r.SiteId;
            s.Firepower = r.ChallengeFirepower;
            if (r.ChallengeWary)
            {
                s.Wary = true;
                s.Lookout = true;
                s.Barter = false;
                if (s.Objective == RoomObjective.Trade) s.Objective = RoomObjective.Sneak;
            }
            s.EnemyHpPct = r.ChallengeHpPct;
            s.EnemyDamagePct = r.ChallengeDamagePct;
            s.EnemyHitBonus = r.ChallengeHitBonus;
            s.EnemyMoveBonus = r.ChallengeMoveBonus;
            s.EnemyFirst = r.ChallengeEnemyFirst;
            s.PerkNoPain = r.PerkNoPain;
            s.PerkNightBlind = r.PerkNightBlind;
            s.PerkGunShy = r.PerkGunShy;
            s.PerkShed = r.PerkShed;
            s.GrudgeHere = n != null && n.Id == r.GrudgeNode;
            s.EnemyArmored = n != null ? n.ChallengeArmored : 0;

            s.EnemyArmoredFrom = n == null ? 0 : r.Nodes.Where(o => o.Id < n.Id).Sum(o => o.ChallengeArmored);
        }





        public static int ApplyLoadout(Route r, Loadout lo, RulesConfig c)
        {
            if (r == null || lo == null) return 0;
            lo.HealPct = r.ChallengeHealPct;
            if (!Has(r.Challenge, Wound)) return 0;
            int hp = lo.Hp < 0 ? c.PlayerMaxHp : lo.Hp;
            int cut = (c.PlayerMaxHp * c.ChallengeWoundPct + 50) / 100;
            int after = Math.Max(1, hp - cut);
            lo.Hp = after;
            return hp - after;
        }




        public sealed class Supply
        {
            public string Id;
            public int Weight;
            public Supply(string id, int weight) { Id = id; Weight = weight; }
        }





        public static readonly Supply[] Supplies =
        {
            new Supply("small_pistol_ammo", 10), new Supply("heavy_pistol_ammo", 10),
            new Supply(SellerStock.Ammo45, 10), new Supply(SellerStock.Ammo12, 10),
            new Supply("small_pistol_ammo_p", 2), new Supply("heavy_pistol_ammo_p", 2),
            new Supply("bandage_item", 10), new Supply("hemostatic_bandage_item", 8), new Supply("topical_bandage_item", 8),
            new Supply("tilapia_skin_graft", 3), new Supply("common_medical", 3), new Supply("blood_bag", 3),
            new Supply("smelling_salt", 3), new Supply("caffeine_pill", 2), new Supply("salve", 1),
            new Supply("cup_noodle", 4), new Supply("energy_drink", 3), new Supply("zerochew", 3),
            new Supply("gun_part", 2), new Supply("smoke_grenade", 1), new Supply("flashbang_grenade", 1),
        };


        public sealed class Oddity
        {
            public string Id;
            public int Weight;
            public Oddity(int weight, string id) { Weight = weight; Id = id; }
        }



        public const string BrokenAlarm = "nightrun.broken_alarm", BrokenFurnace = "nightrun.broken_furnace", BrokenMoistureFarm = "nightrun.broken_moisture_farm";


        public static readonly string[] Cassettes = BuildCassettes();

        private static string[] BuildCassettes()
        {
            var list = new List<string>();
            for (int i = 1; i <= 14; i++) { list.Add("cassette" + i); list.Add("cassette" + i + "l"); list.Add("cassette" + i + "d"); }
            return list.ToArray();
        }














        public static readonly Oddity[] Oddities =
        {
            new Oddity(2, SiteLoot.CassetteFull), new Oddity(2, SiteLoot.CassetteWorn), new Oddity(2, SiteLoot.CassetteBroken),
            new Oddity(4, "laser_toy"),
            new Oddity(3, "black_lamp"),
            new Oddity(3, "scav_token"),
            new Oddity(2, "fridge"),
            new Oddity(1, "furnace"),
            new Oddity(1, "desequencer"),
            new Oddity(1, BrokenAlarm),
            new Oddity(1, BrokenFurnace),
            new Oddity(1, BrokenMoistureFarm),
        };


        public static bool IsMachineOddity(string id)
        {
            switch (id)
            {
                case "fridge": case "security_alarm": case "furnace": case "desequencer": case "mirage_projector":
                case BrokenAlarm: case BrokenFurnace: case BrokenMoistureFarm:
                    return true;
                default: return false;
            }
        }






        public static List<string> SendHomeList(IEnumerable<string> carriedIds, bool down)
        {
            var list = new List<string>();
            if (down || carriedIds == null) return list;
            foreach (string id in carriedIds) if (IsMachineOddity(id)) list.Add(id);
            return list;
        }


        public static bool IsOddity(string id)
        {
            if (id == null) return false;
            foreach (Oddity o in Oddities)
            {
                if (o.Id == id) return true;
                string[] g;
                if (SiteLoot.Groups.TryGetValue(o.Id, out g) && Array.IndexOf(g, id) >= 0) return true;
            }
            return false;
        }





        public static LootTier TierByPrice(int price)
        {
            return price < 33 ? LootTier.Common : price < 95 ? LootTier.Good : price <= 300 ? LootTier.Hot : LootTier.Jackpot;
        }


        internal const int TierScale = 100000;

        private static readonly Dictionary<string, SiteLootTable> _tables = new Dictionary<string, SiteLootTable>();








        public static SiteLootTable TableFor(string siteId, bool oddities, RulesConfig c)
        {
            SiteLootTable b = SiteLoot.For(siteId);
            if (b == null) return null;
            string key = siteId + "|" + oddities + "|" + c.ChallengeSupplyCommonPct + "," + c.ChallengeSupplyGoodPct + "," + c.ChallengeOddityCommonPct + ","
                + c.ChallengeOddityGoodPct + "," + c.ChallengeOddityHotPct + "," + c.ChallengeOddityJackpotPct;
            SiteLootTable t;
            lock (_tables)
            {
                if (_tables.TryGetValue(key, out t)) return t;
                var tiers = new object[4][];
                for (int k = 0; k < 4; k++) tiers[k] = BuildTier(b, (LootTier)k, oddities, c);
                object[] junk = new object[b.Junk.Count * 2];
                for (int i = 0; i < b.Junk.Count; i++) { junk[2 * i] = b.Junk[i].Key; junk[2 * i + 1] = b.Junk[i].Value; }
                t = new SiteLootTable(siteId, tiers[0], tiers[1], tiers[2], tiers[3], junk);
                _tables[key] = t;
            }
            return t;
        }


        public static LootTier SupplyTier(SiteLootTable b, string id)
        {
            int at = b.TierOf(id);
            return at >= 0 ? (LootTier)at : TierByPrice(Math.Max(0, SiteLoot.Price(id)));
        }

        private static object[] BuildTier(SiteLootTable b, LootTier tier, bool oddities, RulesConfig c)
        {
            double baseTotal = b.TierTotal(tier);
            double supTotal = 0, oddTotal = 0;
            foreach (Supply s in Supplies) if (SupplyTier(b, s.Id) == tier) supTotal += s.Weight;
            foreach (Oddity o in Oddities) if (TierByPrice(SiteLoot.Price(o.Id)) == tier) oddTotal += o.Weight;
            double sp = supTotal > 0 ? Math.Max(0, c.ChallengeSupplyPct(tier)) : 0;
            double op = oddTotal > 0 ? Math.Max(0, c.ChallengeOddityPct(tier)) : 0;
            double bp = baseTotal > 0 ? Math.Max(0, 100 - sp - op) : 0;
            var order = new List<string>();
            var share = new Dictionary<string, double>();
            Action<string, double> add = (id, v) =>
            {
                if (v <= 0) return;
                double had;
                if (share.TryGetValue(id, out had)) share[id] = had + v;
                else { share[id] = v; order.Add(id); }
            };
            foreach (KeyValuePair<string, int> e in b.Tier(tier)) add(e.Key, bp * e.Value / baseTotal);
            foreach (Supply s in Supplies) if (SupplyTier(b, s.Id) == tier) add(s.Id, sp * s.Weight / supTotal);
            if (oddities) foreach (Oddity o in Oddities) if (TierByPrice(SiteLoot.Price(o.Id)) == tier) add(o.Id, op * o.Weight / oddTotal);
            double sum = 0;
            foreach (string id in order) sum += share[id];
            var list = new List<object>();
            foreach (string id in order)
            {
                list.Add(id);
                list.Add(Math.Max(1, (int)Math.Round(share[id] / sum * TierScale)));
            }
            return list.ToArray();
        }


        private static int CountOf(int hundredths, Rng rng)
        {
            if (hundredths <= 0) return 0;
            int n = hundredths / 100, frac = hundredths % 100;
            if (frac > 0 && rng.Percent(frac)) n++;
            return n;
        }


        public static int ExtraCount(int points, string siteId, Rng rng, RulesConfig c) { return CountOf(ExtraPct(points, siteId, c), rng); }







        public static List<BoxItem> RollExtra(SiteLootTable site, int count, int alert, LootTrip trip, List<BoxItem> box, Func<string, int> cells, int capacity,
            Rng rng, RulesConfig c, out int dropped, int tierPct = 100)
        {
            dropped = 0;
            var got = new List<BoxItem>();
            if (site == null || count <= 0) return got;
            if (trip == null) trip = new LootTrip();
            int searched = trip.Searched;
            int used = 0;
            var inBox = new List<string>();
            if (box != null) foreach (BoxItem b in box) { if (b.Filler) continue; inBox.Add(b.Id); if (cells != null) used += cells(b.Id); }
            for (int i = 0; i < count; i++)
            {
                var filler = new List<bool>();
                List<string> ids = SiteLoot.Roll(site, 1, alert, trip, false, rng, c, filler, inBox, 0, tierPct);
                int need = 0;
                if (cells != null) for (int k = 0; k < ids.Count; k++) if (!filler[k]) need += cells(ids[k]);
                if (cells != null && used + need > capacity) { dropped++; continue; }
                used += need;
                for (int k = 0; k < ids.Count; k++)
                {
                    got.Add(new BoxItem { Id = ids[k], Tier = Math.Max(0, site.TierOf(ids[k])), Filler = filler[k], ChallengeKind = 2 });
                    if (!filler[k]) inBox.Add(ids[k]);
                }
            }
            trip.Searched = searched;
            return got;
        }


        public static void FillersLast(List<BoxItem> box)
        {
            if (box == null) return;
            var keep = box.FindAll(b => !b.Filler);
            if (keep.Count == box.Count) return;
            keep.AddRange(box.FindAll(b => b.Filler));
            box.Clear();
            box.AddRange(keep);
        }







        public static int ApplyBoxes(Route route, int points, int alert, LootTrip trip, Rng rng, RulesConfig c, Func<string, int> cells = null, int capacity = 0)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native)
            {
                int outcome = default;
                if (!NRD.HiveExtra.Allow(route, ref outcome)) return outcome;
            }
#endif
            if (route == null || points <= 0) return 0;
            var condRng = new Rng(rng.State ^ 0x1A3C5E7F0D2B4F61UL);
            var pureRng = new Rng(rng.State ^ 0x375A9D1C4E6B2F83UL);
            int added = 0;
            var order = new List<RouteNode>();
            foreach (RouteNode n in route.Nodes) if (!n.Core && !n.Boss) order.Add(n);
            foreach (RouteNode n in route.Nodes) if (n.Core) order.Add(n);
            foreach (RouteNode n in route.Nodes) if (n.Boss && !n.Core) order.Add(n);
            foreach (RouteNode n in order)
            {
                if (n.Boxes == null) continue;
                SiteLootTable site = SiteLoot.ForRun(n.Goods, points, c);
                int tierPct = BoxLoot.RoomTierPct(n, route.SiteId, c);
                foreach (List<BoxItem> box in n.Boxes)
                {
                    int dropped;

                    int extra = CountOf(ExtraPct(points, route.SiteId, c) * (trip != null ? trip.CountPct : 100) / 100, rng);
                    List<BoxItem> more = RollExtra(site, extra, alert, trip, box, cells, capacity, rng, c, out dropped, tierPct);
                    foreach (BoxItem it in more) { box.Add(it); if (!it.Filler) added++; }
                    FillersLast(box);
                }
            }
            BoxLoot.AssignConditions(route, condRng, c);
            BoxLoot.AssignPurity(route, pureRng, c);
            return added;
        }
    }
}
