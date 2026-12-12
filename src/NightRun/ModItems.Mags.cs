using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class ModItems
    {
        private static void RegisterMags(ModItemDirectory dir)
        {
            foreach (OwnMagDef m in OwnMags.All) { OwnMagDef mm = m; Add(dir, mm.Id, () => OwnMagItem(mm)); }
        }

        private static GameItem OwnMagItem(OwnMagDef m)
        {
            GameItem item = ItemDirectory.CreateEmptyItem(m.Id);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, m.Sprite);
            item.name = Loc.T(m.LocKey + "_name");
            item.shortDescription = Loc.T(m.LocKey + "_desc");
            item.EnableManufacturer("meridian");
            item.SetValue(m.Value);
            GunModHelper.InitGunModMagazine(item);
            int[] p = m.Pct, f = m.Flat;
            GunModHelper.InitGunMod(item, p[0], p[1], p[2], p[3], p[4], p[5]);
            GunModHelper.InitGunModBaseStats(item, f[0], f[1], f[2], f[3], f[4], f[5]);
            item.ModifyTag(Magazines.CapacityTag, t => t.Enable().SetInt(m.Rounds));
            var guns = new List<string>();
            foreach (OwnGunDef g in OwnGuns.All) if (Array.IndexOf(g.Mags, m.Id) >= 0) guns.Add(g.Id);
            GunModHelper.AllowOnlyWeapon(guns.ToArray(), item);

            try { BindPlacement(item); }
            catch (Exception e) { ProbeLog.Line("[弹匣] " + m.Id + " 挂不上配件位置表（游戏不是 1.0.1？），装得上、不贴图：" + e.GetType().Name); }
            return item;
        }


        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void BindPlacement(GameItem mod)
        {
            GunModHelper.UsePlacementTable(mod);
        }


        internal static bool? DevBelt;





        internal static void PreloadBelt(GameItem gun)
        {
            if (gun == null || gun.identifier != OwnGuns.Mg) return;
            RulesConfig cfg = RunSession.Config;
            if (!cfg.OwnGuns || !(DevBelt ?? RNG.Roll(cfg.MgBeltPreloadPct))) return;
            ProbeLog.Try("宵禁预装弹链箱", () =>
            {
                PreBuiltItemHelper.FitGunMod(gun, OwnMags.Belt);
                GunHelper.UpdateCurrentGunStats(gun);
                ProbeLog.Line("[弹匣] " + gun.identifier + " 预装弹链箱：" + (GameBridge.MagOf(gun) != null ? "装上了" : "没装上"));
            });
        }
    }
}
