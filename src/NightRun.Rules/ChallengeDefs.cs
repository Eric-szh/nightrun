using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public static partial class Challenge
    {

        public sealed class RouteFx
        {
            public readonly Route R;
            public readonly RulesConfig C;

            public readonly int Level;

            public readonly bool Holes;

            public readonly List<RouteNode> Order, RatOrder;

            public RouteFx(Route r, RulesConfig c, int level, bool holes, List<RouteNode> order, List<RouteNode> ratOrder)
            {
                R = r; C = c; Level = level; Holes = holes; Order = order; RatOrder = ratOrder;
            }
        }


        public sealed class LoadoutFx
        {
            public readonly Route R;
            public readonly RulesConfig C;
            public readonly int Level;

            public readonly int Hp;

            public int Cut;

            public LoadoutFx(Route r, RulesConfig c, int level, int hp) { R = r; C = c; Level = level; Hp = hp; }
        }


        public sealed class Def
        {

            public readonly string Key;



            public readonly int Points;

            public readonly int MaxLevel;

            public readonly bool Restricted;

            public readonly RunDifficulty Rank;

            public readonly bool NeedsLookout;

            public readonly int ExpertLevel, MasterLevel;

            public readonly bool PackCalmOnly;

            public readonly bool BarsInsurance;

            public readonly string CalmDesc;

            public readonly Func<RulesConfig, int[]> DescNums;

            public readonly Action<RouteFx> OnRoute;

            public readonly Action<LoadoutFx> OnLoadout;

            public readonly string Elsewhere;

            public bool IsDifficulty { get { return Rank != RunDifficulty.Normal; } }


            public string[] Sites
            {
                get
                {
                    if (!Restricted) return null;
                    var ids = new List<string>();
                    foreach (SiteDef s in NightRun.Rules.Sites.All) if (At(this, s.Id)) ids.Add(s.Id);
                    return ids.ToArray();
                }
            }

            public Def(string key, int points, int maxLevel, bool restricted, RunDifficulty rank, bool needsLookout, int expertLevel, int masterLevel, bool packCalmOnly,
                bool barsInsurance, string calmDesc, Func<RulesConfig, int[]> descNums, Action<RouteFx> onRoute, Action<LoadoutFx> onLoadout, string elsewhere)
            {
                Key = key; Points = points; MaxLevel = maxLevel; Restricted = restricted; Rank = rank; NeedsLookout = needsLookout;
                ExpertLevel = expertLevel; MasterLevel = masterLevel; PackCalmOnly = packCalmOnly; BarsInsurance = barsInsurance; CalmDesc = calmDesc;
                DescNums = descNums; OnRoute = onRoute; OnLoadout = onLoadout; Elsewhere = elsewhere;
            }
        }




        private static readonly Func<RulesConfig, int[]> NoNums = c => new int[0];


        public static readonly Def[] All =
        {

            new Def(key: Crowded, points: 1, maxLevel: 3, restricted: false, rank: RunDifficulty.Normal, needsLookout: false, expertLevel: 0, masterLevel: 0, packCalmOnly: false,
                barsInsurance: false, calmDesc: null, descNums: c => new[] { c.ChallengeCrowd }, onRoute: LayCrowded, onLoadout: null, elsewhere: null),

            new Def(key: Armed, points: 2, maxLevel: 1, restricted: true, rank: RunDifficulty.Normal, needsLookout: true, expertLevel: 0, masterLevel: 0, packCalmOnly: false,
                barsInsurance: false, calmDesc: null, descNums: c => new[] { c.ChallengeArmed }, onRoute: LayArmed, onLoadout: null, elsewhere: null),

            new Def(key: Lookout, points: 1, maxLevel: 1, restricted: true, rank: RunDifficulty.Normal, needsLookout: false, expertLevel: 1, masterLevel: 1, packCalmOnly: true,
                barsInsurance: false, calmDesc: "lookout_desc_camp", descNums: NoNums, onRoute: LayLookout, onLoadout: null, elsewhere: null),
            new Def(key: Tough, points: 1, maxLevel: 5, restricted: false, rank: RunDifficulty.Normal, needsLookout: true, expertLevel: 1, masterLevel: 2, packCalmOnly: false,
                barsInsurance: false, calmDesc: null, descNums: c => new[] { c.ChallengeHpPct }, onRoute: f => f.R.ChallengeHpPct = 100 + f.C.ChallengeHpPct * f.Level, onLoadout: null, elsewhere: null),

            new Def(key: Fierce, points: 1, maxLevel: 5, restricted: false, rank: RunDifficulty.Normal, needsLookout: true, expertLevel: 1, masterLevel: 2, packCalmOnly: false,
                barsInsurance: false, calmDesc: null, descNums: c => new[] { c.ChallengeDamagePct, c.ChallengeHitPct }, onRoute: LayFierce, onLoadout: null, elsewhere: null),
            new Def(key: NoInsure, points: 1, maxLevel: 1, restricted: false, rank: RunDifficulty.Normal, needsLookout: true, expertLevel: 0, masterLevel: 0, packCalmOnly: false,
                barsInsurance: true, calmDesc: null, descNums: NoNums, onRoute: null, onLoadout: null, elsewhere: "InsuranceBlocked"),
            new Def(key: Light, points: 2, maxLevel: 1, restricted: false, rank: RunDifficulty.Normal, needsLookout: true, expertLevel: 0, masterLevel: 0, packCalmOnly: false,
                barsInsurance: false, calmDesc: null, descNums: NoNums, onRoute: null, onLoadout: null, elsewhere: "LightBlocks,LightLocks"),
            new Def(key: Armor, points: 1, maxLevel: 1, restricted: false, rank: RunDifficulty.Normal, needsLookout: true, expertLevel: 0, masterLevel: 0, packCalmOnly: false,
                barsInsurance: false, calmDesc: null, descNums: c => new[] { c.ChallengeArmored }, onRoute: LayArmor, onLoadout: null, elsewhere: null),

            new Def(key: Meds, points: 1, maxLevel: 3, restricted: false, rank: RunDifficulty.Normal, needsLookout: true, expertLevel: 0, masterLevel: 0, packCalmOnly: false,
                barsInsurance: false, calmDesc: null, descNums: c => new[] { c.ChallengeHealCutPct }, onRoute: f => f.R.ChallengeHealPct = HealPct(f.Level, f.C), onLoadout: null, elsewhere: null),
            new Def(key: Wound, points: 1, maxLevel: 1, restricted: false, rank: RunDifficulty.Normal, needsLookout: true, expertLevel: 0, masterLevel: 0, packCalmOnly: false,
                barsInsurance: false, calmDesc: null, descNums: c => new[] { c.ChallengeWoundPct }, onRoute: null, onLoadout: CutWound, elsewhere: null),
            new Def(key: Fast, points: 1, maxLevel: 1, restricted: false, rank: RunDifficulty.Normal, needsLookout: false, expertLevel: 0, masterLevel: 0, packCalmOnly: false,
                barsInsurance: false, calmDesc: null, descNums: c => new[] { c.ChallengeMoveBonus }, onRoute: f => f.R.ChallengeMoveBonus = f.C.ChallengeMoveBonus, onLoadout: null, elsewhere: null),
            new Def(key: First, points: 3, maxLevel: 1, restricted: false, rank: RunDifficulty.Normal, needsLookout: false, expertLevel: 0, masterLevel: 0, packCalmOnly: false,
                barsInsurance: false, calmDesc: null, descNums: NoNums, onRoute: f => f.R.ChallengeEnemyFirst = true, onLoadout: null, elsewhere: null),

            new Def(key: Firepower, points: 1, maxLevel: 2, restricted: true, rank: RunDifficulty.Normal, needsLookout: true, expertLevel: 1, masterLevel: 2, packCalmOnly: false,
                barsInsurance: false, calmDesc: null, descNums: NoNums, onRoute: f => f.R.ChallengeFirepower = f.Level, onLoadout: null, elsewhere: null),

            new Def(key: Expert, points: 3, maxLevel: 1, restricted: false, rank: RunDifficulty.Expert, needsLookout: false, expertLevel: 0, masterLevel: 0, packCalmOnly: false,
                barsInsurance: false, calmDesc: null, descNums: NoNums, onRoute: null, onLoadout: null, elsewhere: "DifficultyOf"),
            new Def(key: Master, points: 5, maxLevel: 1, restricted: false, rank: RunDifficulty.Master, needsLookout: false, expertLevel: 0, masterLevel: 0, packCalmOnly: false,
                barsInsurance: false, calmDesc: null, descNums: NoNums, onRoute: null, onLoadout: null, elsewhere: "DifficultyOf"),
        };


        public static readonly string[] NeedLookoutInCamp = Array.ConvertAll(Array.FindAll(All, d => d.NeedsLookout), d => d.Key);



        private static void LayCrowded(RouteFx f)
        {
            int crowd = f.C.ChallengeCrowd * f.Level;
            if (crowd <= 0) return;
            if (f.Holes) Tonight.Spread(f.RatOrder, crowd, (n, g) => true, n => { n.Extra++; n.TonightRats++; });
            else Tonight.Spread(f.Order, crowd, (n, g) => true, n => n.TonightExtra++);
        }


        private static void LayArmed(RouteFx f)
        {
            string site = f.R.SiteId, melee = ArmedChars(site);
            Tonight.Spread(f.Order, f.C.ChallengeArmed, (n, g) => Tonight.Count(n.Layout, Sites.ZoneOf(site, n).Swap ?? melee) - n.TonightToGun > g, n => n.TonightToGun++);
        }


        private static void LayLookout(RouteFx f)
        {
            f.R.ChallengeWary = true;
            foreach (RouteNode n in f.R.Nodes) n.NoTrade = n.Kind == RoomKind.Trade && Sites.ZoneOf(f.R.SiteId, n).Lookout == true;
        }

        private static void LayFierce(RouteFx f)
        {
            f.R.ChallengeDamagePct = 100 + f.C.ChallengeDamagePct * f.Level;
            f.R.ChallengeHitBonus = f.C.ChallengeHitPct * f.Level;
        }


        private static void LayArmor(RouteFx f)
        {
            Tonight.Spread(f.Holes ? f.RatOrder : f.Order, f.C.ChallengeArmored,
                (n, g) => Tonight.Count(n.Layout, Tonight.People) + n.TonightExtra + (f.Holes ? n.Layout.Reinforcements + n.Extra : 0) - n.TonightFewer > g,
                n => n.ChallengeArmored++);
        }


        private static void CutWound(LoadoutFx f)
        {
            f.Cut = f.Hp - Math.Max(1, f.Hp - (f.C.PlayerMaxHp * f.C.ChallengeWoundPct + 50) / 100);
        }
    }
}
