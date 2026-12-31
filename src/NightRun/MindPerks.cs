using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{





    internal static class MindPerks
    {

        internal const string WasGun = "nightrun.was_oldgun", WasArm = "nightrun.was_arm";


        internal const string GiftGun = "nightrun.gift_oldgun", GiftAmmo = "nightrun.gift_oldgun_ammo";

        private const string GunIssuedKey = "perk_oldgun_issued", GunOwedKey = "perk_oldgun_owed", AmmoOwedKey = "perk_oldgun_ammo_owed", ArmIssuedKey = "perk_arm_issued";

        internal static void ForgetGun() { Set(GunOwedKey, true); }
        internal static void ForgetAmmo() { Set(AmmoOwedKey, true); }

        internal static void AddToEditable(List<StartingPerk> list)
        {
            foreach (string id in Perks.All)
            {
                StartingPerk p = StartingPerkList.GetModPerk(id);
                if (p != null && !list.Exists(x => x != null && x.id == id)) list.Add(p);
            }
        }


        internal static bool Gone(string perkId)
        {
            if (perkId == Perks.OldGun) return Get(GunIssuedKey) && !Get(GunOwedKey) && Tagged(WasGun) == null && !Perks.Has(perkId);
            if (perkId == Perks.Arm) return Get(ArmIssuedKey) && Tagged(WasArm) == null && !Perks.Has(perkId);
            return false;
        }

        internal static void OnAdded(string perkId)
        {
            if (perkId == Perks.OldGun) AddGun();
            else if (perkId == Perks.Arm) AddArm();
            else return;
            ProbeLog.Flush();
        }

        internal static void OnRemoved(string perkId)
        {
            if (perkId == Perks.OldGun) RemoveGun();
            else if (perkId == Perks.Arm) RemoveArm();
            else return;
            ProbeLog.Flush();
        }

        private static void AddGun()
        {
            if (Get(GunOwedKey)) return;
            GameItem old = Tagged(WasGun);
            if (old != null)
            {
                old.DisableTag(WasGun, true);
                Keepsake.Mark(old);
                old.SyncModifiedState();
                ProbeLog.Line("[重编程] 老伙计：认回原来那把，uniqueId " + old.uniqueId);
                return;
            }
            Set(GunIssuedKey, true);
            if (!PlaceGun(Hand)) Set(GunOwedKey, true);
            if (!PlaceAmmo(Hand)) Set(AmmoOwedKey, true);
        }

        private static bool PlaceGun(Func<GameItem, bool> put)
        {
            GameItem gun = PreBuiltItemHelper.CreateRevolver(ItemFeatureList.EquipmentCondition.Fair);
            Keepsake.Mark(gun);
            gun.EnableTag(GiftGun, true);
            bool ok = put(gun);
            ProbeLog.Line("[重编程] 老伙计：左轮" + (ok ? "给到了" : "没放下，下一个早上再放"));
            return ok;
        }

        private static bool PlaceAmmo(Func<GameItem, bool> put)
        {
            GameItem ammo = DirectoryMaster.Item(ModItems.Ammo45, true);
            ammo.EnableTag(GiftAmmo, true);
            bool ok = put(ammo);
            ProbeLog.Line("[重编程] 老伙计：子弹" + (ok ? "给到了" : "没放下，下一个早上再放"));
            return ok;
        }





        private static bool Hand(GameItem item)
        {
            if (EmporiumEntry.Instance.frontInvWindow.IsVisible()) return Mentor.Place(item);
            return GameBridge.PutInStore(item, "[重编程]", "下一个早上再放");
        }


        public static void OnShutterOpened()
        {
            if (!Perks.Has(Perks.OldGun)) return;
            if (Get(GunOwedKey) && PlaceGun(Mentor.Place)) Set(GunOwedKey, false);
            if (Get(AmmoOwedKey) && PlaceAmmo(Mentor.Place)) Set(AmmoOwedKey, false);
        }

        private static void RemoveGun()
        {
            if (Get(GunOwedKey)) return;
            Set(GunIssuedKey, true);
            GameItem gun = null;
            foreach (GameItem it in MyArm.Everything())
                if (Keepsake.Is(it) && !MyArm.Is(it)) { gun = it; break; }
            if (gun == null) { ProbeLog.Line("[重编程] 老伙计：店里、身上没找到那把左轮"); return; }
            Keepsake.Unmark(gun);
            gun.EnableTag(WasGun, true);
            gun.SyncModifiedState();
            ProbeLog.Line("[重编程] 老伙计：左轮变回普通的枪，uniqueId " + gun.uniqueId);
        }

        private static void AddArm()
        {
            GameItem old = Tagged(WasArm);
            if (old != null)
            {
                MyArm.Wear(old);
                ProbeLog.Line("[重编程] 义体左臂：认回原来那只，uniqueId " + old.uniqueId);
                return;
            }
            GameItem hand = MyArm.Make();
            bool ok = hand != null && Hand(hand);
            ProbeLog.Line("[重编程] 义体左臂：机械手" + (ok ? "给到了" : "没放下，下一个早上再给"));
        }

        private static void RemoveArm()
        {
            GameItem arm = MyArm.Find();

            if (arm == null) { ProbeLog.Line("[重编程] 义体左臂：店里、身上没找到装着的那只"); return; }
            Set(ArmIssuedKey, true);
            MyArm.TakeOff(arm);
            arm.EnableTag(WasArm, true);
            arm.SyncModifiedState();
            ProbeLog.Line("[重编程] 义体左臂：机械手变回普通的手，uniqueId " + arm.uniqueId);
        }

        private static GameItem Tagged(string tag)
        {
            foreach (GameItem it in MyArm.Everything())
                if (it != null && it.IsTag(tag)) return it;
            return null;
        }

        private static bool Get(string key) { return ModHelper.GetModDataBool(NightRunMod.Id, key, false); }
        private static void Set(string key, bool value) { ModHelper.SetModDataBool(NightRunMod.Id, key, value); }
    }

    [HarmonyPatch(typeof(MindReprogrammerHelper), "GetEditablePerks")]
    internal static class MindListPatch
    {
        private static void Postfix(List<StartingPerk> __result)
        {
            if (__result != null) ProbeLog.Try("重编程器：列出长夜特质", () => MindPerks.AddToEditable(__result));
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 重编程器列表补丁装不上，长夜的特质不会列出来: " + ex.Message);
            return null;
        }
    }

    [HarmonyPatch(typeof(MindReprogrammerHelper), "CanApply")]
    internal static class MindCanApplyPatch
    {
        private static void Postfix(StartingPerk definition, ref bool __result)
        {
            if (!__result || definition == null) return;
            bool gone = false;
            ProbeLog.Try("重编程器：能不能加回来", () => gone = MindPerks.Gone(definition.id));
            if (gone) __result = false;
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 重编程器判定补丁装不上: " + ex.Message);
            return null;
        }
    }

    [HarmonyPatch(typeof(MindReprogrammerHelper), "GetBlockTooltip")]
    internal static class MindTooltipPatch
    {
        private static void Postfix(StartingPerk definition, ref string __result)
        {
            if (__result != null || definition == null) return;
            string text = null;
            ProbeLog.Try("重编程器：加不回来的说明", () => { if (MindPerks.Gone(definition.id)) text = Loc.T("nightrun.perk.readd_gone"); });
            if (text == null) return;
            __result = text;
#if !NR_RELEASE
            DevLast = definition.id + "：" + text;
#endif
        }

#if !NR_RELEASE

        internal static string DevLast;
#endif

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 重编程器说明补丁装不上: " + ex.Message);
            return null;
        }
    }

    [HarmonyPatch(typeof(MindReprogrammerHelper), "OnPerkAdded")]
    internal static class MindAddedPatch
    {
        private static void Postfix(string perkId) { ProbeLog.Try("重编程器：加上特质", () => MindPerks.OnAdded(perkId)); }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 重编程器添加补丁装不上，加老伙计、义体左臂不发东西: " + ex.Message);
            return null;
        }
    }

    [HarmonyPatch(typeof(MindReprogrammerHelper), "OnPerkRemoved")]
    internal static class MindRemovedPatch
    {
        private static void Postfix(string perkId) { ProbeLog.Try("重编程器：去掉特质", () => MindPerks.OnRemoved(perkId)); }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 重编程器移除补丁装不上: " + ex.Message);
            return null;
        }
    }
}
