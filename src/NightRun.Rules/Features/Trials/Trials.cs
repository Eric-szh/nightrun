using System;

namespace NightRun.Rules
{




    public static class Trials
    {

        public static readonly string[] Functions = { "register_target_rule", "register_hold_rule", "register_ally_item", "ally_item_fields", "register_ponder", "ponder_fields", };

        public static readonly string[] Acts = { "alert", "lure", "retarget", "drain", "swap_cell", "hold", "release" };

        internal static readonly string[] Options = { "place 的 item", "place 的 part_of", "break_attack 的 only", "on_hit 的 drain" };

        internal static readonly string[] Rows = { "pin_name", "pin_desc", "pin_icon", "pin_picture", "on_hit_when", "opens_doors", "from_item" };

        internal static readonly string[] Stats = { "through_cover" };
        internal static readonly string[] Moments = { "cleared" };

        internal static readonly string[] Keys = { "held_by", "held", "bleeding", "hostile", "has_gun", "spare_cells", "ponder" };


        internal static bool Open(string[] list, string name, string source)
        {
#if NR_RELEASE
            return source == GunRegistry.BuiltInSource || Array.IndexOf(list, name) < 0;
#else
            return !DevAsRelease || source == GunRegistry.BuiltInSource || Array.IndexOf(list, name) < 0;
#endif
        }


        internal static string Why(string name) { return name + " 还在试用，这一版没开放"; }

#if !NR_RELEASE

        public static bool DevAsRelease;
#endif
    }
}
