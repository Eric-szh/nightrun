using System;
using System.Collections.Generic;
using System.Linq;

namespace NightRun.Rules
{

    public enum RunDifficulty { Normal = 0, Expert = 1, Master = 2 }













    public static partial class Challenge
    {
        public const string Crowded = "crowded", Armed = "armed", Lookout = "lookout", Tough = "tough", Fierce = "fierce", NoInsure = "noinsure", Light = "light",
            Armor = "armor", Meds = "meds", Wound = "wound", Fast = "fast", First = "first",

            Firepower = "firepower", Expert = "expert", Master = "master";


        public static ChallengeDef[] All { get { return ModRegistry.Cached(RegKinds.Challenges); } }


        private const int MostFirepower = 2;


        private static bool Any(IEnumerable<string> keys, Predicate<ChallengeDef> what)
        {
            foreach (ChallengeDef d in All) if (what(d) && Has(keys, d.Key)) return true;
            return false;
        }


        public static RunDifficulty DifficultyOf(IEnumerable<string> keys)
        {
            RunDifficulty best = RunDifficulty.Normal;
            foreach (ChallengeDef d in All) if (d.Rank > best && Has(keys, d.Key)) best = d.Rank;
            return best;
        }


        public static ChallengeDef OfRank(RunDifficulty rank)
        {
            foreach (ChallengeDef d in All) if (d.IsDifficulty && d.Rank == rank) return d;
            return null;
        }





        public static List<KeyValuePair<string, int>> Bundle(RunDifficulty rank, string siteId)
        {
            var list = new List<KeyValuePair<string, int>>();
            if (rank == RunDifficulty.Normal) return list;
            bool calm = Sites.Calm(siteId);

            foreach (bool calmOnly in new[] { false, true })
                foreach (ChallengeDef d in All)
                {
                    int lv = rank == RunDifficulty.Master ? d.MasterLevel : d.ExpertLevel;
                    if (lv > 0 && d.PackCalmOnly == calmOnly && (calm || !calmOnly) && At(d, siteId)) list.Add(new KeyValuePair<string, int>(d.Key, lv));
                }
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

        public static ChallengeDef Of(string key)
        {
            foreach (ChallengeDef d in All) if (d.Key == key) return d;
            return null;
        }


        public static bool At(ChallengeDef d, string siteId)
        {
            return d != null && d.At(siteId);
        }

        public static bool At(string key, string siteId) { return At(Of(KeyOf(key)), siteId); }


        public static int Points(string key, RulesConfig c)
        {
            ChallengeDef d = Of(KeyOf(key));
            return d == null ? 0 : d.Points;
        }




        public static int MaxPoints(string siteId, RulesConfig c)
        {
            int n = 0;
            foreach (ChallengeDef d in All) if (At(d, siteId) && !d.IsDifficulty) n += d.Points * d.MaxLevel;
            return n;
        }




        public static int NextCap(int cap, int points, int max, int step) { return points >= cap ? Math.Min(max, Math.Max(cap + step, points)) : cap; }


        public static int RewardBasis(Route r, string siteId, RulesConfig c) { return r == null ? 0 : Math.Min(Total(r.Challenge, siteId, c), r.ChallengeCap); }




        private static string Split(string entry, out int level)
        {
            entry = entry.Trim();
            int at = entry.IndexOf(':');
            string key = (at < 0 ? entry : entry.Substring(0, at)).Trim().ToLowerInvariant();
            if (at >= 0 && Of(key) == null)
            {
                at = entry.IndexOf(':', at + 1);
                key = at < 0 ? entry : entry.Substring(0, at);
            }
            if (at < 0 || !int.TryParse(entry.Substring(at + 1).Trim(), out level)) level = 1;
            return key;
        }


        public static string KeyOf(string entry) { int level; return entry == null ? null : Split(entry, out level); }


        public static int LevelOf(string entry)
        {
            int level;
            if (entry == null) return 0;
            Split(entry, out level);
            return level;
        }

        private static string EntryOf(string key, int level) { return level <= 1 ? key : key + ":" + level; }





        public static List<string> Parse(string s)
        {
            var got = new Dictionary<string, int>();
            if (!string.IsNullOrEmpty(s))
                foreach (string part in s.Split(','))
                {
                    string k = KeyOf(part);
                    ChallengeDef d = Of(k);
                    if (d == null) continue;
                    int lv = Math.Max(1, Math.Min(d.MaxLevel, LevelOf(part)));
                    int had;
                    if (!got.TryGetValue(k, out had) || lv > had) got[k] = lv;
                }
            var list = new List<string>();
            RunDifficulty rank = DifficultyOf(got.Keys);
            foreach (ChallengeDef d in All) { int lv; if (got.TryGetValue(d.Key, out lv) && (!d.IsDifficulty || d.Rank == rank)) list.Add(EntryOf(d.Key, lv)); }
            return list;
        }




        public static List<string> ParseOld(string s)
        {
            List<string> list = Parse(s);
            return Has(list, Master) ? WithLevel(list, First, 0) : list;
        }

        public static string Encode(IEnumerable<string> keys) { return keys == null ? "" : string.Join(",", Parse(string.Join(",", keys))); }




        public static string Stored(IEnumerable<string> keys, string was)
        {
            var parts = new List<string>();
            string known = Encode(keys);
            if (known != "") parts.Add(known);
            foreach (string part in (was ?? "").Split(','))
            {
                string key = KeyOf(part);
                if (key.IndexOf(':') >= 0 && Of(key) == null) parts.Add(part);
            }
            return string.Join(",", parts);
        }





        public static string ArmedChars(string siteId) { SiteDef s = Sites.ById(siteId); return s != null ? s.ArmedSwap : Tonight.Melee; }

        internal static string ArmedIn(string siteId, RouteNode n) { return Sites.ZoneOf(siteId, n).Swap ?? ArmedChars(siteId); }


        public static bool NeedsLookout(string key, string siteId)
        {
            ChallengeDef d = Of(KeyOf(key));
            return d != null && d.NeedsLookout && Sites.Calm(siteId);
        }


        public static bool LookoutMissing(ChallengeDef d, string siteId, Func<string, int> levelOf) { return d != null && NeedsLookout(d.Key, siteId) && levelOf(Lookout) == 0; }


        public static string[] NeedLookoutInCamp { get { return Array.ConvertAll(Array.FindAll(All, d => d.NeedsLookout), d => d.Key); } }


        public static string DescKey(ChallengeDef d, string siteId, bool insured, IEnumerable<string> on)
        {

            if (d.FirepowerDesc != null && Any(Effective(on, siteId), x => x.Firepower)) return d.FirepowerDesc;
            if (d.BarsInsurance && insured) return "nightrun:nightrun.challenge.noinsure_insured";
            if (d.CalmDesc != null && Sites.Calm(siteId)) return d.CalmDesc;
            return d.DescKey;
        }


        public static List<string> Effective(IEnumerable<string> keys, string siteId)
        {
            var list = new List<string>();
            if (keys == null) return list;
            List<string> parsed = WithBundle(keys, siteId);
            foreach (string e in parsed)
            {
                ChallengeDef d = Of(KeyOf(e));
                if (At(d, siteId) && !LookoutMissing(d, siteId, k => Level(parsed, k))) list.Add(e);
            }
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
            ChallengeDef d = Of(key);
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


        public static int HealPct(int cut, RulesConfig c) { return 100 - Math.Max(0, Math.Min(c.ChallengeHealCutMax, cut)); }


        public static bool InsuranceBlocked(IEnumerable<string> keys)
        {
            return Any(keys, d => d.BarsInsurance);
        }






        public static bool LightBlocks(IEnumerable<string> keys, int handsFilled, bool heldIsWeapon)
        {
            return LightLocks(keys) && (handsFilled > 1 || handsFilled == 1 && !heldIsWeapon);
        }


        public static bool LightLetsPick(int handsFilled, bool isWeapon) { return handsFilled == 0 && isWeapon; }


        public static bool LightLocks(IEnumerable<string> routeChallenge) { return Any(routeChallenge, d => d.LightHands); }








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
            bool rats = Sites.FromHoles(r.SiteId);
            List<RouteNode> holes = rats ? Tonight.RatOrder(r, site, order) : order;
            int crowd = Sum(r, c, d => d.More);
            Tonight.MorePeople(r, holes, crowd);

            Tonight.Spread(order, Sum(r, c, d => d.ToGun), (n, g) => Tonight.Count(n.Layout, ArmedIn(r.SiteId, n)) - n.TonightToGun > g, n => n.TonightToGun++);

            Tonight.Spread(holes, Sum(r, c, d => d.Armored),
                (n, g) => Tonight.LayoutHeads(n, rats) + n.TonightExtra - n.TonightFewer > g, n => n.ChallengeArmored++);
            r.ChallengeHpPct = 100 + Sum(r, c, d => d.HpPct);
            r.ChallengeDamagePct = 100 + Sum(r, c, d => d.DamagePct);
            r.ChallengeHitBonus = Sum(r, c, d => d.Hit);
            r.ChallengeMoveBonus = Sum(r, c, d => d.Move);
            r.ChallengeHealPct = HealPct(Sum(r, c, d => d.HealCutPct), c);
            r.ChallengeFirepower = Math.Min(MostFirepower, Sum(r, c, d => d.Firepower ? 1 : 0));
            r.ChallengeEnemyFirst = Any(r.Challenge, d => d.EnemyFirst);
            if (!Any(r.Challenge, d => d.Wary)) return;
            r.ChallengeWary = true;
            foreach (RouteNode n in r.Nodes) n.NoTrade = n.Kind == RoomKind.Trade && Sites.ZoneOf(r.SiteId, n).Lookout == true;
        }


        private static int Sum(Route r, RulesConfig c, Func<ChallengeDef, SiteNum> pick)
        {
            int n = 0;
            foreach (ChallengeDef d in All) { int lv = Level(r.Challenge, d.Key); if (lv > 0) n += pick(d).Of(c) * lv; }
            return n;
        }





        public static void Setup(Route r, RouteNode n, RoomSetup s)
        {
            if (r == null || s == null) return;
            s.Difficulty = r.Difficulty;
            s.SiteId = r.SiteId;
            s.Firepower = r.ChallengeFirepower;
            if (r.ChallengeWary && Sites.ZoneOf(r.SiteId, n).Lookout == true)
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
            s.GrudgeAllies = s.GrudgeHere && r.GrudgeAllies;
            s.EnemyArmored = n != null ? n.ChallengeArmored : 0;

            s.EnemyArmoredFrom = n == null ? 0 : r.Nodes.Where(o => o.Id < n.Id).Sum(o => o.ChallengeArmored);
            foreach (ChallengeDef d in All) { int lv = Level(r.Challenge, d.Key); if (lv > 0) d.Lend(s.States, StateOn.Room, lv); }
        }





        public static int ApplyLoadout(Route r, Loadout lo, RulesConfig c)
        {
            if (r == null || lo == null) return 0;
            lo.HealPct = r.ChallengeHealPct;
            int pct = Sum(r, c, d => d.WoundPct);
            if (pct <= 0) return 0;
            int hp = lo.Hp < 0 ? c.PlayerMaxHp : lo.Hp, cut = hp - Math.Max(1, hp - (c.PlayerMaxHp * pct + 50) / 100);
            lo.Hp = hp - cut;
            return cut;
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
            list.AddRange(carriedIds);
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

        private static readonly Dictionary<SiteLootTable, Dictionary<string, SiteLootTable>> _tables = new Dictionary<SiteLootTable, Dictionary<string, SiteLootTable>>();


        internal static void ForgetTables() { lock (_tables) _tables.Clear(); }








        public static SiteLootTable TableFor(string siteId, bool oddities, RulesConfig c) { return TableFor(SiteLoot.For(siteId), oddities, c); }


        public static SiteLootTable TableFor(SiteLootTable b, bool oddities, RulesConfig c)
        {
            if (b == null) return null;
            string key = oddities + "|" + c.ChallengeSupplyCommonPct + "," + c.ChallengeSupplyGoodPct + "," + c.ChallengeOddityCommonPct + ","
                + c.ChallengeOddityGoodPct + "," + c.ChallengeOddityHotPct + "," + c.ChallengeOddityJackpotPct;
            SiteLootTable t;
            lock (_tables)
            {
                Dictionary<string, SiteLootTable> made;
                if (!_tables.TryGetValue(b, out made)) _tables[b] = made = new Dictionary<string, SiteLootTable>();
                if (made.TryGetValue(key, out t)) return t;
                var tiers = new object[4][];
                for (int k = 0; k < 4; k++) tiers[k] = BuildTier(b, (LootTier)k, oddities, c);
                object[] junk = new object[b.Junk.Count * 2];
                for (int i = 0; i < b.Junk.Count; i++) { junk[2 * i] = b.Junk[i].Key; junk[2 * i + 1] = b.Junk[i].Value; }
                t = new SiteLootTable(b.Id, tiers[0], tiers[1], tiers[2], tiers[3], junk);
                made[key] = t;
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
            foreach (Supply s in Supplies) if (!LootGone.Has(s.Id) && SupplyTier(b, s.Id) == tier) supTotal += s.Weight;
            foreach (Oddity o in Oddities) if (!LootGone.Has(o.Id) && TierByPrice(SiteLoot.Price(o.Id)) == tier) oddTotal += o.Weight;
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
            foreach (Supply s in Supplies) if (!LootGone.Has(s.Id) && SupplyTier(b, s.Id) == tier) add(s.Id, sp * s.Weight / supTotal);
            if (oddities) foreach (Oddity o in Oddities) if (!LootGone.Has(o.Id) && TierByPrice(SiteLoot.Price(o.Id)) == tier) add(o.Id, op * o.Weight / oddTotal);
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
    }
}
