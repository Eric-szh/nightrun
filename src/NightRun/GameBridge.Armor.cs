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

            ArmorPiece def = item != null ? ArmorDefs.New(item.identifier, cfg) : null;
            int dflt = item != null && item.identifier == Abilities.RatGuardId ? cfg.RatGuardDur
                : item != null && item.identifier == Rules.Repute.HeadscarfId ? cfg.HeadscarfDur
                : def != null ? def.Max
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
            ProbeLog.Try("护甲卖价", () => RefreshArmorValue(item));


            ProbeLog.Try("护甲受损图", () => ArmorHelper.RefreshDamageSprite(item));
            ProbeLog.Try("护甲受损图", () => OwnArmorArt.Refresh(item));
        }





        public static void RefreshArmorValue(GameItem item)
        {
            if (item == null) return;
            int full = ArmorDefs.FullValue(item.identifier);
            if (full <= 0) return;
            RulesConfig cfg = RunSession.Config;
            int value = ArmorDefs.WornValue(full, ArmorNow(item, cfg), ArmorMax(item, cfg));
            if (item.unitValue == value) return;
            ProbeLog.Line("[护甲价] " + item.identifier + "（" + item.uniqueId + "）耐久 " + ArmorNow(item, cfg) + "/" + ArmorMax(item, cfg) + "，价 " + item.unitValue + " → " + value);
            item.unitValue = value;
        }







        public static ArmorPiece PieceOf(GameItem item, RulesConfig cfg)
        {
            if (item == null || !GearWindow.IsArmorItem(item) || WornGear.Is(item.identifier)) return null;
            string id = item.identifier;
            bool tagged = item.IsTag(ArmorHelper.ARMOR_TAG);
            ArmorPiece def = ArmorDefs.New(id, cfg);
            int max = ArmorMax(item, cfg), dur = ArmorNow(item, cfg);
            int eff, prot, acc, dodge;
            if (tagged)
            {
                eff = item.ReadTagInt(ArmorHelper.ARMOR_EFFICIENCY);
                prot = item.ReadTagInt(ArmorHelper.ARMOR_PROTECTION);
                acc = item.ReadTagInt(ArmorHelper.ARMOR_ACCURACY_MODIFIER);
                dodge = item.ReadTagInt(ArmorHelper.ARMOR_DODGE_MODIFIER);
            }
            else if (def != null)
            {
                eff = def.Eff / Math.Max(1, cfg.ArmorEffScale); prot = def.Prot / Math.Max(1, cfg.ArmorProtScale); acc = def.Acc; dodge = def.Dodge;
            }
            else { eff = 4; prot = 0; acc = 0; dodge = 0; }
            if (eff <= 0 && prot <= 0 && (ArmorDefs.IsLining(id) || id == Abilities.RatGuardId)) eff = 4;
            ArmorPiece p = ArmorDefs.FromVanilla(id, dur, max, eff, prot, acc, dodge, GearWindow.IsPlate(item), cfg);
            p.Fixable = ArmorDefs.IsLining(id);
            p.Reinforced = OreUse.IsReinforced(item);
            return p;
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
                if (child != null && Abilities.IsWatchSight(child.identifier, PartFxOf(child))) return true;
            return false;
        }


        internal static GunPart PartFxOf(GameItem part)
        {
            return GunParts.Of(part.identifier, StrTag(part, GunParts.FxTag), name =>
            {
                if (_calLogged.Add("fx|" + part.identifier + "|" + name))
                    ProbeLog.Line("[装备] " + part.identifier + " 的 " + GunParts.FxTag + " 里有 \"" + name + "\"，不认识，跳过这一个");
            });
        }


        internal static GunPart FittedFx(GameItem gun)
        {
            GunPart p = GunPart.None;
            foreach (GameItem child in gun.FindAllChildItems()) if (child != null) p |= PartFxOf(child);
            return p;
        }




        public static WeaponSpec UtilityBladeSpec(GameItem item, RulesConfig cfg)
        {
            WeaponClass cls;
            if (item == null || !Abilities.IsCounterWeapon(item.identifier) || !Melee.TryGetValue(item.identifier, out cls)) return null;
            return OreUse.MeleeSpec(item, cls, cfg);
        }
    }
}
