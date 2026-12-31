using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class PonderGroup
    {
        public readonly string Name, Chapter, Icon;
        internal PonderGroup(string name, string chapter, string icon) { Name = name; Chapter = chapter; Icon = icon; }
    }


    public static class PonderGroups
    {
        public static readonly PonderGroup[] All =
        {
            new PonderGroup("controls", "basics", "nr_icon_mouse"),
            new PonderGroup("resource", "basics", "nr_icon_breathe"),
            new PonderGroup("shooting", "arms", "nr_icon_aim"),
            new PonderGroup("guns", "arms", "nightrun.gun_meridian_rifle"),
            new PonderGroup("care", "arms", "nr_icon_reload_jam_s"),
            new PonderGroup("armor", "arms", "nightrun.plate_standard"),
            new PonderGroup("melee", "close", "kitchen_cleaver"),
            new PonderGroup("gear", "close", "nr_icon_grenade"),
            new PonderGroup("foes", "enemy", "nr_icon_intent"),
            new PonderGroup("stealth", "enemy", "nr_icon_act_watch"),
            new PonderGroup("identity", "enemy", "nr_icon_witness"),
            new PonderGroup("food", "survival", "nr_icon_haul"),
            new PonderGroup("drugs", "survival", "nr_icon_pill"),
            new PonderGroup("leave", "survival", "nr_icon_leave"),
        };

        internal static readonly string[] Names = Array.ConvertAll(All, g => g.Name);

        public static PonderGroup Of(string name) { return Array.Find(All, g => g.Name == name); }
    }
}
