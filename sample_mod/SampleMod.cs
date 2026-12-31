using System;
using NightRunSample;
using UnityEngine;

namespace YourMod
{
    /// <summary>
    /// 模组的入口。物品和登记都放在 ModHook.OnModItemDirectoryInit 里：开游戏后第一次进店时跑一次。
    /// The entry point. Items and registrations go in ModHook.OnModItemDirectoryInit, which runs once, the first time a store loads.
    /// </summary>
    public class SampleMod : IMod
    {
        public void Init(ModManifest manifest)
        {
            ModHook.OnModItemDirectoryInit += Register;
            // TestGun.PutInStore();    // 试枪用：读档后往店里放一把 | For testing: puts one in your store after loading
            // GuideUpgrade.PutDrillInStore();    // 试升级树用 | For trying the upgrade tree
        }

        public void OnEnable() { }
        public void OnDisable() { }

        private static void Register(ModItemDirectory dir)
        {
            if (dir == null) return;
            dir.Add("yourmod.sealed_parcel", Parcel);
            dir.Add("yourmod.rangefinder", Rangefinder);
            SampleGun.Register(dir);
            dir.Add("yourmod.drill", GuideUpgrade.Drill);
            dir.Add("yourmod.spare_cap", GuideUpgrade.Cap);
            dir.Add("yourmod.scrap_plate", GuideUpgrade.Scrap);
            dir.Add("yourmod.buzzer", GuideUpgrade.Buzzer);

            // 没装长夜，或者版本太旧，Lookup 返回 null | Lookup returns null without The Long Night, or with an old version
            Func<string, object> nightrun = name => ModHelper.Lookup<Delegate>("nightrun", name);
            if (nightrun("register_site") == null || nightrun("register_site_moment") == null) { Debug.Log("[yourmod] The Long Night (interface version 3) not found"); return; }
            if (nightrun("register_enemy") == null || nightrun("register_card") == null) { Debug.Log("[yourmod] The Long Night interface version 4 not found"); return; }
            GuideFigure.Register(nightrun);   // 接口版本 16，旧版它自己不登记 | Interface version 16; does nothing on older versions
            GuideFoe.Register(nightrun);
            GuideSite.Register(nightrun);
            GuideChallengeButton.Register(nightrun);   // 接口版本 14，旧版它自己不登记 | Interface version 14; does nothing on older versions
            GuideAlly.Register(nightrun);
            GuideGround.RegisterStack(nightrun);
            GuideGround.Register(nightrun);   // 旧版没有 register_ground，它自己不登记 | Does nothing on older versions
            GuideSupport.Register(nightrun);   // 接口版本 7，旧版它自己不登记 | Interface version 7; does nothing on older versions
            GuideSupport.RegisterExtras(nightrun);
            GuideRats.Register(nightrun);   // 接口版本 10，旧版它自己不登记 | Interface version 10; does nothing on older versions
            GuideUpgrade.Register(nightrun);   // 接口版本 12，旧版它自己不登记 | Interface version 12; does nothing on older versions
            GuideNight.Register(nightrun);   // 接口版本 18，旧版它自己不登记 | Interface version 18; does nothing on older versions
            GuidePonder.Register(nightrun);   // 接口版本 15，旧版它自己不登记 | Interface version 15; does nothing on older versions
        }

        /// <summary>那个地点的货里有一件自己的物品 | The site's loot includes one item of our own</summary>
        private static GameItem Parcel()
        {
            GameItem item = ItemDirectory.CreateEmptyItem("yourmod.sealed_parcel");
            item.SetSpriteAndShape("Items/items_misc", "manual1");
            item.name = ModHelper.GetLocalized("yourmod", "parcel_name");
            item.SetValue(45);
            return item;
        }

        /// <summary>放进辅助格的测距仪，效果在 GuideNight.cs | The rangefinder for the utility slot; its effect is in GuideNight.cs</summary>
        private static GameItem Rangefinder()
        {
            GameItem item = ItemDirectory.CreateEmptyItem("yourmod.rangefinder");
            item.SetSpriteAndShapeFromMod("yourmod", "spare_cap");   // 借用备用电容的图 | Borrows the spare capacitor's picture
            item.name = ModHelper.GetLocalized("yourmod", "rangefinder_name");
            item.SetValue(90);
            return item;
        }
    }
}
