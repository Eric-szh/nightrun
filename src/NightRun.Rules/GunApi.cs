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
            { "gun_fields", new Func<Dictionary<string, string>>(Fields) },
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

            { "register_trait", new Action<string, string, Dictionary<string, object>>(ModRegistry.Trait) },
            { "trait_fields", new Func<Dictionary<string, string>>(TraitFields.Help) },

            { "register_action", new Action<string, string, Dictionary<string, object>, Action<Dictionary<string, object>>>(ModRegistry.Action) },
            { "action_fields", new Func<Dictionary<string, string>>(ActFields.Help) },

            { "register_ground", new Action<string, string, Dictionary<string, object>>(ModRegistry.Ground) },

            { "register_locked_box", new Action<string, string, Dictionary<string, object>>(ModRegistry.LockedBox) },
            { "locked_box_fields", new Func<Dictionary<string, string>>(LockedBoxFields.Help) },
            { "register_fire_mode", new Action<string, string, Dictionary<string, object>, Action<Dictionary<string, object>>>(FireModes.Register) },
            { "fire_mode_fields", new Func<Dictionary<string, string>>(ModeFields) },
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

        private static Dictionary<string, string> Fields()
        {
            var d = new Dictionary<string, string>
            {
                { "source", "必填：你的模组 ID | Required: your mod ID" },
                { "layer", "main（缺省），或 fallback：排在物品标签后面 | main (default) or fallback: read after item tags" },
                { "source_name", "属性面板里来源写什么，不写就是模组 ID | Source name in the gun panel, defaults to the mod ID" },
                { "show_source", "属性面板写不写来自哪个模组 | Show the source in the gun panel" },
            };
            foreach (GunField f in GunFields.All) d[f.Name] = f.Zh + " | " + f.En;
            return d;
        }

        private static Dictionary<string, string> ModeFields()
        {
            var d = new Dictionary<string, string>();
            foreach (GunField f in FireModes.Fields) if (Array.IndexOf(FireModes.OwnFields, f.Name) < 0) d[f.Name] = f.Zh + " | " + f.En;
            return d;
        }

        private static object ReadConfig(string key)
        {
            Func<RulesConfig> now = Config;
            object v = ConfigKeys.Get((now != null ? now() : null) ?? Placements.Default, key);
            if (v == null) GunRegistry.Say("[登记枪] read_config 没有这个配置：" + (key ?? "null"));
            return v;
        }
    }
}
