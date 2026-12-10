using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {



        public const string ArmorNowTag = "current_armor_value";
        public const string ArmorMaxTag = "current_max_armor_value";


        public static int ArmorMax(GameItem item, RulesConfig cfg)
        {

            int dflt = item != null && item.identifier == Abilities.RatGuardId ? cfg.RatGuardDur
                : item != null && item.identifier == Rules.Repute.HeadscarfId ? cfg.HeadscarfDur
                : cfg.ArmorDurPerLayer;
            if (item == null || !item.IsTag(ArmorMaxTag)) return dflt;
            TagState s = item.GetTagReadonly(ArmorMaxTag);
            int v = s != null ? s.GetInt() : 0;
            return v > 0 ? v : dflt;
        }


        public static int ArmorNow(GameItem item, RulesConfig cfg)
        {
            int max = ArmorMax(item, cfg);
            if (item == null || !item.IsTag(ArmorNowTag)) return max;
            TagState s = item.GetTagReadonly(ArmorNowTag);
            return s == null ? max : Math.Max(0, Math.Min(max, s.GetInt()));
        }


        public static void SetArmorNow(GameItem item, int perUnit)
        {
            if (item == null) return;
            item.ModifyTag(ArmorNowTag, t => t.Enable().SetInt(perUnit));
        }


        public static string AmmoLabel(int key) { return "口径 " + AmmoKeys.Caliber(key) + " " + AmmoKeys.Name(AmmoKeys.Kind(key)); }


        public static bool HasTacticalLight(GameItem gun)
        {
            if (gun == null) return false;
            foreach (GameItem child in gun.FindAllChildItems())
                if (child != null && child.identifier == TacticalLightId) return true;
            return false;
        }






        public static bool HasChild(GameItem gun, string id)
        {
            if (gun == null) return false;
            foreach (GameItem child in gun.FindAllChildItems())
                if (child != null && child.identifier == id) return true;
            return false;
        }

        public static bool HasWatchSight(GameItem gun)
        {
            if (gun == null) return false;
            foreach (GameItem child in gun.FindAllChildItems())
                if (child != null && Abilities.IsWatchSight(child.identifier)) return true;
            return false;
        }




        public static WeaponSpec UtilityBladeSpec(GameItem item, RulesConfig cfg)
        {
            WeaponClass cls;
            if (item == null || !Abilities.IsCounterWeapon(item.identifier) || !Melee.TryGetValue(item.identifier, out cls)) return null;
            return OreUse.MeleeSpec(item, cls, cfg);
        }
    }
}
