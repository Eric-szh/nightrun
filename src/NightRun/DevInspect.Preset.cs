#if !NR_RELEASE

using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static GameItem _psqMachete, _psqBandage, _psqKnife, _psqBay, _psqSnack, _psqPack;
        private static string _psqRecord = "", _psqNote = "";
        private static int _psqKey, _psqAmmoBefore, _psqMoreRounds;

        private static int GroundCount() { return EmporiumEntry.Instance.afterhourInventory.childItems.Count; }

        private static bool PrSetup()
        {
            if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            string w;
            EmporiumEntry e = EmporiumEntry.Instance;
            foreach (GameItem g0 in new List<GameItem>(e.afterhourInventory.childItems)) if (g0 != null) g0.Destroy();
            if (GroundCount() > 0) return Fail("地面清不空");
            RunSession.DevReloadCarried();
            _psqPack = ModHelper.SpawnItem("backpack_medium");
            if (_psqPack == null) return Fail("背包生成失败");
            e.afterhourPocketSlotInvBackpack.TryAcceptAll(_psqPack);
            if (e.afterhourPocketSlotInvBackpack.childItem != _psqPack) return Fail("背包放不进背包槽");

            GameItem m = ModHelper.SpawnItem("combat_machete");
            if (m == null) return Fail("砍刀生成失败");
            if (!GearWindow.DevPut(0, m, out w)) return Fail("砍刀进不了左手：" + w);
            GameItem b = ModHelper.SpawnItem("bandage_item");
            if (b == null || !GameBridge.DevIntoPack(b)) return Fail("绷带放不进背包");
            _psqRecord = GameBridge.EncodeEntries(GameBridge.CarriedEntries());

            m.Destroy(); b.Destroy();
            RunSession.DevReloadCarried();
            _psqMachete = GameBridge.DevStoreGive("combat_machete", out w); if (_psqMachete == null) return Fail(w);
            _psqBandage = GameBridge.DevStoreGive("bandage_item", out w); if (_psqBandage == null) return Fail(w);
            _psqBay = GameBridge.DevStoreGive("storage_bay", out w) ?? GameBridge.DevStoreGive("makeshift_storage_bay", out w);
            if (_psqBay == null) return Fail(w);
            _psqKnife = GameBridge.DevGiveInto(_psqBay, "kitchen_knife", out w); if (_psqKnife == null) return Fail(w);
            return true;
        }

        private static void AddPresetSteps()
        {
            _steps.Add(new Step
            {
                Slug = "pr-record", Name = "记：左手砍刀、背包绷带，单子里砍刀带 @0", Shot = false,
                Stage = PrSetup,
                Check = () => (_psqRecord.Contains("combat_machete=1@0") && _psqRecord.Contains("bandage_item=1") && !_psqRecord.Contains("bandage_item=1@") ? "对" : "不对") + "：单子 '" + _psqRecord + "'"
            });
            _steps.Add(new Step
            {
                Slug = "pr-before", Name = "补齐前：目标板右栏'上次的装备'一块写尚缺几样，下面有'补齐装备'", Pause = 1f,
                Look = "右栏'保险'下面一块'上次的装备'：'共 3 样，尚缺 3 样'和按钮；块和别的块对齐、没压住没出界",
                Stage = () => { RunSession.DevShowPreset(_psqRecord + ";kitchen_knife=1"); return true; },
                Check = () => (RunSession.DevPresetLack() == 3 ? "对" : "不对") + "：尚缺 " + RunSession.DevPresetLack() + " 样（预期 3）"
            });
            _steps.Add(new Step
            {
                Slug = "pr-pull", Name = "补齐：砍刀回左手、绷带和储藏区里的厨刀进背包，地面空", Pause = 1f,
                Look = "右栏'上次的装备'一块写'已全部带上'，块下面一行'已带上 3 样。'；装备窗口左手是砍刀",
                Stage = () => { _psqNote = RunSession.DevPullPreset(_psqRecord + ";kitchen_knife=1"); return true; },
                Check = () =>
                {
                    bool hand = GearWindow.ItemIn(0) == _psqMachete;
                    string band = GameBridge.DevWhere(_psqBandage), knife = GameBridge.DevWhere(_psqKnife);
                    bool ok = hand && band == "背包" && knife == "背包" && GroundCount() == 0 && RunSession.DevPresetLack() == 0;
                    return (ok ? "对" : "不对") + "：砍刀在左手 " + hand + "；绷带 " + band + "；厨刀 " + knife + "；地面 " + GroundCount() + " 件；还缺 " + RunSession.DevPresetLack() + " 样；提示 '" + _psqNote.Replace("\n", " ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "pr-armed", Name = "手上已经有砍刀再补：不拒绝，只补新加的零食", Shot = false, Pause = 1f,
                Stage = () =>
                {
                    string w;
                    _psqSnack = GameBridge.DevStoreGive("li_eat_snackbar", out w); if (_psqSnack == null) return Fail(w);
                    _psqNote = RunSession.DevPullPreset(_psqRecord + ";kitchen_knife=1;li_eat_snackbar=1");
                    return true;
                },
                Check = () =>
                {
                    bool hand = GearWindow.ItemIn(0) == _psqMachete;
                    string snack = GameBridge.DevWhere(_psqSnack);
                    bool ok = hand && snack == "背包" && GroundCount() == 0;
                    return (ok ? "对" : "不对") + "：砍刀还在左手 " + hand + "；零食 " + snack + "；地面 " + GroundCount() + " 件；提示 '" + _psqNote.Replace("\n", " ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "pr-full", Name = "放不下：没背包、两个口袋塞满，补一卷绷带，停下并说明", Pause = 1f,
                Look = "右栏'上次的装备'一块下面写'空间不足，未能带上：…'；块和别的块对齐、没压住没出界；外出地面窗口里是空的",
                Stage = () =>
                {
                    string w;
                    EmporiumEntry e = EmporiumEntry.Instance;
                    GameItem pack = e.afterhourPocketSlotInvBackpack.childItem;
                    if (pack != null) pack.Destroy();
                    for (int i = 0; i < 2; i++)
                    {
                        GameItem filler = ModHelper.SpawnItem("li_eat_snackbar");
                        if (filler == null || !GameBridge.DevIntoPocket(filler)) return Fail("口袋塞不满");
                    }
                    RunSession.DevReloadCarried();
                    _psqBandage = GameBridge.DevStoreGive("bandage_item", out w); if (_psqBandage == null) return Fail(w);
                    _psqNote = RunSession.DevPullPreset("bandage_item=1");
                    return true;
                },
                Check = () =>
                {
                    bool inStore = _psqBandage.parentInventory != null && !DevSpots.OnBody(_psqBandage);
                    bool ok = inStore && GroundCount() == 0 && _psqNote.Contains("未能带上");
                    return (ok ? "对" : "不对") + "：绷带还在店里 " + inStore + "；地面 " + GroundCount() + " 件；提示 '" + _psqNote.Replace("\n", " ") + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "pr-ammo", Name = "背包里已有一叠子弹，补齐又拿来一叠：备弹按两叠合计记", Shot = false, Pause = 1f,
                Stage = () =>
                {
                    string w;
                    EmporiumEntry e = EmporiumEntry.Instance;
                    GameItem old = e.afterhourPocketSlotInvBackpack.childItem;
                    if (old != null) old.Destroy();
                    foreach (GameSlotInventory pk in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                        if (pk != null && pk.childItem != null) pk.childItem.Destroy();
                    _psqPack = ModHelper.SpawnItem("backpack_medium");
                    if (_psqPack == null) return Fail("背包生成失败");
                    e.afterhourPocketSlotInvBackpack.TryAcceptAll(_psqPack);
                    if (e.afterhourPocketSlotInvBackpack.childItem != _psqPack) return Fail("背包放不进背包槽");
                    GameItem have = ModHelper.SpawnItem("small_pistol_ammo");
                    if (have == null || !GameBridge.DevIntoPack(have)) return Fail("子弹放不进背包");
                    RunSession.DevReloadCarried();
                    if (!GameBridge.AmmoKeyOf(have, out _psqKey)) return Fail("认不出这是哪种子弹");
                    _psqAmmoBefore = RunSession.DevStateAmmo(_psqKey);
                    GameItem more = GameBridge.DevStoreGive("small_pistol_ammo", out w); if (more == null) return Fail(w);
                    _psqMoreRounds = GameBridge.AmmoRounds(more);
                    _psqNote = RunSession.DevPullPreset("small_pistol_ammo=" + (Math.Max(1, have.unitCount) + Math.Max(1, more.unitCount)));
                    return true;
                },
                Check = () =>
                {
                    int onBody = 0;
                    foreach (GameItem it in EmporiumEntry.Instance.GetAllAfterhourOwnedItems())
                    {
                        int k;
                        if (it != null && DevSpots.OnBody(it) && GameBridge.AmmoKeyOf(it, out k) && k == _psqKey) onBody += GameBridge.AmmoRounds(it);
                    }
                    int state = RunSession.DevStateAmmo(_psqKey), reg = RunSession.DevAmmoLeft(_psqKey);
                    bool ok = _psqMoreRounds > 0 && state == _psqAmmoBefore + _psqMoreRounds && reg == onBody && GroundCount() == 0;
                    return (ok ? "对" : "不对") + "：补来 " + _psqMoreRounds + " 发；备弹记数 " + _psqAmmoBefore + " → " + state + "；登记的物品里共 " + reg + " 发、身上实际 " + onBody + " 发；地面 " + GroundCount() + " 件；提示 '" + _psqNote.Replace("\n", " ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "pr-ammo-go", Name = "出发（目标板同一个函数）：补来的子弹还算这一趟带的", Shot = false, Pause = 1f,
                Stage = () => RunSession.AutoRouteStep() || Fail("出发不了"),
                Check = () =>
                {
                    int state = RunSession.DevStateAmmo(_psqKey), reg = RunSession.DevAmmoLeft(_psqKey);
                    bool ok = RunSession.DevRoute != null && state >= _psqMoreRounds && reg > 0;
                    return (ok ? "对" : "不对") + "：在路线图 " + (RunSession.DevRoute != null) + "；备弹记数 " + state + "；登记的物品里共 " + reg + " 发";
                }
            });
        }
    }
}
#endif
