using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {






        public static string WhereIs(GameItem item)
        {
            switch (ItemPlaces.Find(item))
            {
                case Spot.LeftHand: return Loc.T("nightrun.tip.where_left");
                case Spot.RightHand: return Loc.T("nightrun.tip.where_right");
                case Spot.Armor1:
                case Spot.Armor2:
                case Spot.Vest: return Loc.T("nightrun.tip.where_armor");
                case Spot.Backpack: return Loc.T("nightrun.tip.where_backpack");
                case Spot.Pocket1: return Loc.T("nightrun.tip.where_pocket1");
                case Spot.Pocket2: return Loc.T("nightrun.tip.where_pocket2");
                case Spot.Ground: return Loc.T("nightrun.tip.where_ground");
                case Spot.Utility: return Loc.T("nightrun.gear.utility");
            }
            return null;
        }


        private static string ClassName(WeaponClass cls)
        {
            switch (cls)
            {
                case WeaponClass.Blunt: return "钝器";
                case WeaponClass.Blade: return "利器";
                case WeaponClass.HeavyBlade: return "重利器";
                case WeaponClass.Shock: return "电击";
                default: return "";
            }
        }





        private static string MeleeDetail(WeaponSpec w)
        {
            switch (w.Class)
            {
                case WeaponClass.Blade: case WeaponClass.HeavyBlade: return Loc.T("nightrun.tip.hand_blade", w.Damage);
                case WeaponClass.Shock: return Loc.T("nightrun.tip.hand_shock", w.Damage);
                default: return Loc.T("nightrun.tip.hand_blunt", w.Damage);
            }
        }





        internal static string HandDetail(HandOption o, HeldItem held = null)
        {
            WeaponSpec w = (held ?? o.Held)?.Weapon;
            return w != null && w.Zap == ZapKind.Baton && w.ModeNow == FireMode.Harm ? Loc.T("nightrun.tip.hand_blunt", w.Damage) : o.Detail;
        }


        private static string MeleeDetail(WeaponClass cls, int damage) { return MeleeDetail(new WeaponSpec { Class = cls, Damage = damage }); }


        private static string MeleeTipHead(WeaponClass cls, int damage)
        {
            switch (cls)
            {
                case WeaponClass.Blade: case WeaponClass.HeavyBlade: return Loc.T("nightrun.tip.melee_blade", damage);
                case WeaponClass.Shock: return Loc.T("nightrun.tip.melee_shock", damage);
                default: return Loc.T("nightrun.tip.melee_blunt", damage);
            }
        }


        private static string GunDetail(WeaponSpec w)
        {
            return Loc.T("nightrun.tip.hand_gun", GunDamageText(w, RunSession.Config), Battle.ShownHit(RunSession.Config, w), w.Magazine);
        }
    }
}
