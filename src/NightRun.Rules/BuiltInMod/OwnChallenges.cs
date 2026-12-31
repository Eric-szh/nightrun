using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal static class OwnChallenges
    {
        private const string Text = "nightrun.challenge.";

        public static void Register(string source, Func<string, object> lookup)
        {
            var reg = (Action<string, string, Row>)lookup("register_challenge");
            Action<string, int, int, object[]> add = (name, points, levels, more) =>
            {
                var row = new Row { { "name", Text + name + "_name" }, { "desc", Text + name + "_desc" }, { "points", points }, { "levels", levels } };
                reg(source, name, row.And(more));
            };

            add("crowded", 1, 3, new object[] { "desc_nums", "config:ChallengeCrowd", "more", "config:ChallengeCrowd" });

            add("armed", 2, 1, new object[] { "sites", "listed", "need_lookout", true, "desc_nums", "config:ChallengeArmed", "to_gun", "config:ChallengeArmed", "firepower_desc", Text + "armed_desc_firepower" });

            add("lookout", 1, 1, new object[] { "sites", "listed", "wary", true, "expert_level", 1, "master_level", 1, "pack_calm_only", true, "calm_desc", Text + "lookout_desc_camp" });
            add("tough", 1, 5, new object[] { "need_lookout", true, "expert_level", 1, "master_level", 2, "desc_nums", "config:ChallengeHpPct", "hp_pct", "config:ChallengeHpPct" });

            add("fierce", 1, 5, new object[] { "need_lookout", true, "expert_level", 1, "master_level", 2, "desc_nums", new[] { "config:ChallengeDamagePct", "config:ChallengeHitPct" },
                "damage_pct", "config:ChallengeDamagePct", "hit", "config:ChallengeHitPct" });
            add("noinsure", 1, 1, new object[] { "need_lookout", true, "no_insurance", true });

            add("light", 2, 1, new object[] { "need_lookout", true, "light", true });
            add("armor", 1, 1, new object[] { "need_lookout", true, "desc_nums", "config:ChallengeArmored", "armored", "config:ChallengeArmored" });
            add("meds", 1, 3, new object[] { "need_lookout", true, "desc_nums", "config:ChallengeHealCutPct", "heal_cut_pct", "config:ChallengeHealCutPct" });
            add("wound", 1, 1, new object[] { "need_lookout", true, "desc_nums", "config:ChallengeWoundPct", "wound_pct", "config:ChallengeWoundPct" });
            add("fast", 1, 1, new object[] { "desc_nums", "config:ChallengeMoveBonus", "move", "config:ChallengeMoveBonus" });

            add("first", 3, 1, new object[] { "enemy_first", true });

            add("firepower", 1, 2, new object[] { "sites", "listed", "need_lookout", true, "expert_level", 1, "master_level", 2, "firepower", true });

            add("expert", 3, 1, new object[] { "rank", "expert" });
            add("master", 5, 1, new object[] { "rank", "master" });
        }
    }
}
