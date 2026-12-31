using System;
using System.Collections.Generic;

namespace NightRun.Rules
{



    public static class GunApi
    {

        public static Func<RulesConfig> Config;

        private static readonly Dictionary<string, object> Services = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            { "register_gun", new Action<string, Dictionary<string, object>>(GunRegistry.Register) },
            { "register_with_config", new Action<string, Action<Func<string, object>, Action<string, Dictionary<string, object>>>>(GunRegistry.WithConfig) },
            { "gun_fields", new Func<Dictionary<string, string>>(GunFields.Table.Help) },
            { "read_config", new Func<string, object>(ReadConfig) },

            { "register_stat_line", new Action<string, string, string, Dictionary<string, object>, object>(ModRegistry.StatLine) },
            { "register_state", new Action<string, string, Dictionary<string, object>>(ModRegistry.State) },
            { "register_moment", new Action<string, string, string, Dictionary<string, object>, Action<Dictionary<string, object>>>(ModRegistry.Moment) },
            { "register_commander", new Action<string, string, Dictionary<string, object>, Func<Dictionary<string, object>, object>>(ModRegistry.Commander) },
            { "stat_fields", new Func<string, Dictionary<string, string>>(ModStats.Fields) },
            { "put_state", new Func<string, string, Dictionary<string, object>, bool>(ModRegistry.Put) },
            { "drop_state", new Func<string, string, bool>(ModRegistry.Drop) },
            { "register_target_rule", new Action<string, string, Dictionary<string, object>, Func<Dictionary<string, object>, object>>(ModRegistry.TargetRule) },
            { "register_hold_rule", new Action<string, string, Dictionary<string, object>, Func<Dictionary<string, object>, object>>(ModRegistry.HoldRule) },

            { "register_ally", new Action<string, string, Dictionary<string, object>>(ModRegistry.Ally) },
            { "ally_fields", new Func<Dictionary<string, string>>(AllyFields.Help) },

            { "register_ally_item", new Action<string, string, Dictionary<string, object>>(ModRegistry.AllyItem) },
            { "ally_item_fields", new Func<Dictionary<string, string>>(AllyItemFields.Help) },

            { "register_turret_part", new Action<string, string, Dictionary<string, object>>(ModRegistry.TurretPart) },
            { "turret_part_fields", new Func<Dictionary<string, string>>(TurretPartFields.Help) },

            { "register_board_piece", new Action<string, string, Dictionary<string, object>>(ModRegistry.BoardPiece) },
            { "board_piece_fields", new Func<Dictionary<string, string>>(BoardPiece.Help) },

            { "register_upgrade_tree", new Action<string, string, Dictionary<string, object>>(ModRegistry.UpgradeTree) },
            { "upgrade_tree_fields", new Func<Dictionary<string, string>>(UpgradeTreeDef.Help) },
            { "register_upgrade", new Action<string, string, string, Dictionary<string, object>>(ModRegistry.Upgrade) },
            { "upgrade_fields", new Func<Dictionary<string, string>>(UpgradeDef.Help) },

            { "register_trait", new Action<string, string, Dictionary<string, object>>(ModRegistry.Trait) },
            { "trait_fields", new Func<Dictionary<string, string>>(TraitFields.Help) },

            { "register_action", new Action<string, string, Dictionary<string, object>, Action<Dictionary<string, object>>>(ModRegistry.Action) },
            { "action_fields", new Func<Dictionary<string, string>>(ActFields.Help) },

            { "register_ground", new Action<string, string, Dictionary<string, object>>(ModRegistry.Ground) },
            { "ground_fields", new Func<Dictionary<string, string>>(GroundFields.Help) },

            { "register_mark", new Action<string, string, Dictionary<string, object>>(ModRegistry.Mark) },
            { "mark_fields", new Func<Dictionary<string, string>>(MarkKind.Help) },

            { "register_solid", new Action<string, string, Dictionary<string, object>>(ModRegistry.Solid) },
            { "solid_fields", new Func<Dictionary<string, string>>(SolidDef.Help) },

            { "register_locked_box", new Action<string, string, Dictionary<string, object>>(ModRegistry.LockedBox) },
            { "locked_box_fields", new Func<Dictionary<string, string>>(LockedBoxFields.Help) },

            { "register_ponder", new Action<string, string, Dictionary<string, object>>(ModRegistry.Ponder) },
            { "ponder_fields", new Func<Dictionary<string, string>>(PonderFields.Help) },

            { "register_body", new Action<string, string, Dictionary<string, object>>(ModRegistry.Body) },
            { "body_fields", new Func<Dictionary<string, string>>(BodyFields.Help) },
            { "register_motion", new Action<string, string, Dictionary<string, object>>(ModRegistry.Motion) },
            { "motion_fields", new Func<Dictionary<string, string>>(MotionFields.Help) },
            { "register_skeleton", new Action<string, string, Dictionary<string, object>>(ModRegistry.Skeleton) },
            { "skeleton_fields", new Func<Dictionary<string, string>>(SkeletonFields.Help) },
            { "register_look", new Action<string, string, Dictionary<string, object>>(ModRegistry.Look) },
            { "look_fields", new Func<Dictionary<string, string>>(LookFields.Help) },

            { "register_challenge_button", new Action<string, string, Dictionary<string, object>, Action<Dictionary<string, object>>>(ModRegistry.ChallengeButton) },
            { "challenge_button_fields", new Func<Dictionary<string, string>>(ChallengeButtons.Help) },

            { "register_tonight", new Action<string, string, Dictionary<string, object>>(ModRegistry.TonightRow) },
            { "tonight_fields", new Func<Dictionary<string, string>>(TonightDef.Help) },
            { "register_challenge", new Action<string, string, Dictionary<string, object>>(ModRegistry.ChallengeRow) },
            { "challenge_fields", new Func<Dictionary<string, string>>(ChallengeDef.Help) },
            { "register_elite_affix", new Action<string, string, Dictionary<string, object>>(ModRegistry.Affix) },
            { "elite_affix_fields", new Func<Dictionary<string, string>>(EliteAffixDef.Help) },
            { "register_slot_item", new Action<string, string, Dictionary<string, object>>(ModRegistry.SlotItem) },
            { "slot_item_fields", new Func<Dictionary<string, string>>(UtilityDef.Help) },
            { "register_fire_mode", new Action<string, string, Dictionary<string, object>, Action<Dictionary<string, object>>>(FireModes.Register) },
            { "fire_mode_fields", new Func<Dictionary<string, string>>(FireModes.Table.Help) },
        };


        public static IEnumerable<string> Names
        {
            get
            {
#if NR_RELEASE
                return ReleaseNames;
#else
                return Services.Keys;
#endif
            }
        }

        public static IEnumerable<string> ReleaseNames
        {
            get { foreach (string s in Services.Keys) if (!OnTrial(s)) yield return s; }
        }

        public static string[] Closed
        {
            get
            {
#if NR_RELEASE
                return (string[])Trials.Functions.Clone();
#else
                return new string[0];
#endif
            }
        }

        public static bool OnTrial(string name) { return Array.IndexOf(Trials.Functions, name) >= 0; }


        public static object Lookup(string name)
        {
            object v;
            return name != null && Services.TryGetValue(name, out v) ? v : null;
        }


        internal static object Handed(object v) { var a = v as int[]; return a != null ? a.Clone() : v; }

        internal static RulesConfig ConfigNow { get { return (Config != null ? Config() : null) ?? Placements.Default; } }

        private static object ReadConfig(string key)
        {
            object v = Handed(ConfigKeys.Get(ConfigNow, key));
            if (v == null) GunRegistry.Say("[登记枪] read_config 没有这个配置：" + (key ?? "null"));
            return v;
        }
    }
}
