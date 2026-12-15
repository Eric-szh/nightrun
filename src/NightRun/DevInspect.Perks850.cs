#if !NR_RELEASE
using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static GameItem _p850Machine, _p850Gun, _p850Arm;

        private static void AddPerk850Steps()
        {
            MCheck("p850-setup", "清掉特质和开局物品，拿一台重编程器", () =>
            {
                TakePerks();
                P850Reset();
                _p850Machine = ModHelper.SpawnItem("mind_reprogrammer");
                return _p850Machine != null ? "对" : "不对：生成不出重编程器";
            });
            MCheck("p850-list", "重编程器的列表里有长夜的每一条", () =>
            {
                List<StartingPerk> list = MindReprogrammerHelper.GetEditablePerks();
                var missing = new List<string>();
                foreach (string id in Perks.All)
                    if (!list.Exists(p => p.id == id)) missing.Add(id);
                return (missing.Count == 0 ? "对" : "不对") + "：列表 " + list.Count + " 条，缺 " + string.Join("、", missing.ToArray());
            });
            MCheck("p850-negative", "夜盲症：没有时加不上；有时能去掉，花 1 充能、冷却 5 天", () =>
            {
                P850Charge();
                bool add = MindReprogrammerHelper.CanApply(_p850Machine, StartingPerkList.GetModPerk(Perks.NightBlind));
                GivePerks(Perks.NightBlind);
                P850Apply(Perks.NightBlind);
                int charge = MindReprogrammerHelper.GetCharge(_p850Machine), cool = MindReprogrammerHelper.GetCooldown(_p850Machine);
                return (!add && !Perks.Has(Perks.NightBlind) && charge == 9 && cool == 5 ? "对" : "不对") + "：能加 " + add + "，去掉后还有 " + Perks.Has(Perks.NightBlind) + "，充能 " + charge + "、冷却 " + cool;
            });
            MCheck("p850-gun-add", "加上老伙计：发一把带标记的左轮", () =>
            {
                P850Apply(Perks.OldGun);
                _p850Gun = P850Find(it => Keepsake.Is(it) && !MyArm.Is(it));
                return (Perks.Has(Perks.OldGun) && _p850Gun != null && _p850Gun.identifier == "revolver" ? "对" : "不对") + "：左轮 " + (_p850Gun != null ? _p850Gun.identifier : "没有");
            }, 1f);
            MCheck("p850-gun-remove", "去掉老伙计：左轮变回普通的枪", () =>
            {
                P850Apply(Perks.OldGun);
                bool plain = !Keepsake.Is(_p850Gun) && !_p850Gun.IsTag("NOT_FOR_RESALE");
                return (!Perks.Has(Perks.OldGun) && plain ? "对" : "不对") + "：特质还在 " + Perks.Has(Perks.OldGun) + "，变普通 " + plain;
            }, 1f);
            MCheck("p850-gun-back", "加回来：认回原来那把，不多发", () =>
            {
                int before = P850Count("revolver");
                P850Apply(Perks.OldGun);
                int after = P850Count("revolver");
                return (Keepsake.Is(_p850Gun) && before == after ? "对" : "不对") + "：原来那把认回 " + Keepsake.Is(_p850Gun) + "，左轮 " + before + " → " + after;
            }, 1f);
            MCheck("p850-gun-gone", "去掉后枪没了：加不回来", () =>
            {
                P850Apply(Perks.OldGun);
                _p850Gun.Destroy();
                P850Charge();
                StartingPerk p = StartingPerkList.GetModPerk(Perks.OldGun);
                bool can = MindReprogrammerHelper.CanApply(_p850Machine, p);
                return (!can ? "对" : "不对") + "：能加 " + can;
            }, 1f);
            MCheck("p850-arm-add", "加上义体左臂：发一只受损的手", () =>
            {
                P850Apply(Perks.Arm);
                _p850Arm = MyArm.Find();
                return (Perks.Has(Perks.Arm) && _p850Arm != null ? "对" : "不对") + "：手 " + (_p850Arm != null ? _p850Arm.identifier : "没有");
            }, 1f);
            MCheck("p850-arm-remove", "去掉义体左臂：手变回普通的手", () =>
            {
                P850Apply(Perks.Arm);
                bool plain = !MyArm.Is(_p850Arm) && !Keepsake.Is(_p850Arm) && MyArm.Find() == null;
                return (!Perks.Has(Perks.Arm) && plain ? "对" : "不对") + "：变普通 " + plain;
            }, 1f);
            MCheck("p850-arm-back", "加回来：认回原来那只，不多发", () =>
            {
                int before = P850Count(_p850Arm.identifier);
                P850Apply(Perks.Arm);
                int after = P850Count(_p850Arm.identifier);
                return (MyArm.Find() == _p850Arm && before == after ? "对" : "不对") + "：认回 " + (MyArm.Find() == _p850Arm) + "，手 " + before + " → " + after;
            }, 1f);
            _steps.Add(new Step { Slug = "p850-window", Name = "打开重编程器的窗口", Shot = true, Stage = () => { P850Charge(); MindReprogrammerHelper.OpenWindow(_p850Machine); return true; }, Pause = 1.5f });
            MCheck("p850-tip", "窗口里老伙计那一行带着加不回来的说明", () =>
            {
                string want = Perks.OldGun + "：" + Loc.T("nightrun.perk.readd_gone");
                return (MindTooltipPatch.DevLast == want ? "对" : "不对") + "：" + MindTooltipPatch.DevLast;
            });
            MCheck("p850-done", "关窗口，清掉", () =>
            {
                MindReprogrammerHelper.CloseWindow();
                TakePerks();
                P850Reset();
                _p850Machine.Destroy();
                return "对";
            });
        }

        private static void P850Reset()
        {
            var mine = new List<GameItem>();
            foreach (GameItem it in MyArm.Everything())
                if (it != null && (Keepsake.Is(it) || it.IsTag(MindPerks.WasGun) || it.IsTag(MindPerks.WasArm))) mine.Add(it);
            foreach (GameItem it in mine) it.Destroy();
            foreach (string key in new[] { "perk_oldgun_issued", "perk_oldgun_owed", "perk_arm_issued" }) ModHelper.SetModDataBool(NightRunMod.Id, key, false);
        }


        private static void P850Charge()
        {
            _p850Machine.ModifyTag(MindReprogrammerHelper.CHARGE_INT, t => t.Enable().SetInt(10), true);
            _p850Machine.ModifyTag(MindReprogrammerHelper.COOLDOWN_DAYS_INT, t => t.Enable().SetInt(0), true);
            _p850Machine.SyncModifiedState();
        }

        private static void P850Apply(string perkId)
        {
            P850Charge();
            MindReprogrammerHelper.Apply(_p850Machine, StartingPerkList.GetModPerk(perkId));
        }

        private static GameItem P850Find(Predicate<GameItem> match)
        {
            foreach (GameItem it in MyArm.Everything())
                if (it != null && match(it)) return it;
            return null;
        }

        private static int P850Count(string identifier)
        {
            var seen = new HashSet<GameItem>();
            foreach (GameItem it in MyArm.Everything())
                if (it != null && it.identifier == identifier) seen.Add(it);
            return seen.Count;
        }
    }
}
#endif
