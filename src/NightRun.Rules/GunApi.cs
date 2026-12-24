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
            { "stat_fields", new Func<string, Dictionary<string, string>>(ModStats.Fields) },
            { "put_state", new Func<string, string, Dictionary<string, object>, bool>(ModRegistry.Put) },
            { "drop_state", new Func<string, string, bool>(ModRegistry.Drop) },
            { "register_fire_mode", new Action<string, string, Dictionary<string, object>, Action<Dictionary<string, object>>>(FireModes.Register) },
            { "fire_mode_fields", new Func<Dictionary<string, string>>(ModeFields) },
        };


        public static IEnumerable<string> Names { get { return Services.Keys; } }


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
