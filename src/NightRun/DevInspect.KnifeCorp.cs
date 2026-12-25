#if !NR_RELEASE
using System;
using System.Collections.Generic;
using NightRun.Rules;
using NightRunShared;
using UnityEngine;

namespace NightRun
{







    internal static partial class DevInspect
    {
        private const string KcDagger = "corp_presence_custom_dagger";
        private const string KcAnvil = "corp_presence_forge_anvil";

        private static GameItem _kcAnvilItem;
        private static int _kcBefore;

        private static int KcDaggers()
        {
            int n = 0;
            foreach (GameItem it in EmporiumEntry.Instance.GetAllItems()) if (it != null && it.identifier == KcDagger) n++;
            return n;
        }


        private static void AddKnifeCorpForge(string tag)
        {
            SsCheck("kc-fill-" + tag, "店里放公司增强的锻台，装钢胚、水、电池，打开窗口", (j, s) =>
            {
                string w;
                _kcAnvilItem = GameBridge.DevStoreGive(KcAnvil, out w);
                j.Want(_kcAnvilItem != null, "店里放得下锻台", w);
                if (_kcAnvilItem == null) return;
                foreach (string id in new[] { "corp_presence_forged_billet", "corp_presence_forged_billet", "bottled_water", "energy_credit" })
                {
                    GameItem it = GameBridge.DevStoreGive(id, out w);
                    if (it != null && id == "bottled_water")
                    {
                        WaterHelper.FillWithRustWater(it);
                        s.Add("水瓶现有 " + WaterHelper.GetCurrentCapacityML(it) + " / " + WaterHelper.GetTotalCapacityML(it) + " 毫升");
                    }
                    if (it != null) GraphUtils.TryAcceptAll(_kcAnvilItem, it, -1);
                    bool inside = it != null && it.parentInventory != null && it.parentInventory.GetParentItem() == _kcAnvilItem;
                    s.Add(id + (inside ? " 装上了" : " 没装上 " + w));
                    j.Want(inside, id + " 装进锻台", "没装进");
                }
                _kcBefore = KcDaggers();
                _kcAnvilItem.contentWindow.Show();
            });
            SsAct("kc-strike-" + tag, "点锻台的'锻造'", () =>
            {
                foreach (TreeNodeRender t in UnityEngine.Object.FindObjectsOfType<TreeNodeRender>())
                {
                    MachineryButton b = t.element as MachineryButton;
                    if (b != null && b.hasText && (b.text.Contains("锻造") || b.text.Contains("Forge"))) return GfClick(b, "锻造按钮");
                }
                return Fail("找不到锻造按钮");
            }, 3f);
            SsCheck("kc-made-" + tag, "锻出了一把短刀", (j, s) =>
            {
                int now = KcDaggers();
                s.Add("店里短刀 " + _kcBefore + " → " + now);

                foreach (TMPro.TextMeshProUGUI t in UnityEngine.Object.FindObjectsOfType<TMPro.TextMeshProUGUI>())
                    if (t.text != null && (t.text.Contains("不够") || t.text.Contains("Not enough") || t.text.Contains("放不下"))) s.Add("提示「" + t.text + "」");
                if (_kcAnvilItem != null)
                    foreach (GameItem it in _kcAnvilItem.FindAllChildItems())
                        if (it != null) s.Add("台里 " + it.identifier + (it.IsTag("LIQUID_CONTAINER_TAG") ? " 水 " + WaterHelper.GetTotalVolume(it) : ""));
                j.Want(now == _kcBefore + 1, "锻台锻出一把短刀（1095）", "没锻出来");
                if (_kcAnvilItem != null) _kcAnvilItem.contentWindow.Hide();
            });
        }

        private static void AddKnifeCorpSave()
        {
            SsCheck("kc-save", "存档", (j, s) =>
            {
                bool ok;
                string saved = GameCmds.SaveGame(() => "", x => ProbeLog.Line("[公司增强刀测试] 存档 " + x), out ok);
                j.Want(ok, "存上了", saved);
            });
        }

        private static void AddKnifeCorpSteps(string suite)
        {
            KeepAfterLeave = true;
            SsAct("kc-skip", "目标板点'今晚不外出'回店", () => RunSession.DevSkipTonight() || Fail("目标板没开着"), 1.5f);
            SsAct("kc-skip-confirm", "原版确认框开着就点'离开'", () =>
            {
                if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed();
                return true;
            }, 4f);
            if (suite == "knifecorp-setup")
            {
                SsCheck("kc-start", "忘掉认过的刀，让店里分帧认从头认一遍", (j, s) =>
                {
                    KnifeSlots.DevClearForeign();
                    GameBridge.DevRestartBackgroundScan();
                    s.Add(GameBridge.DevScanState);
                });
                for (int i = 1; i <= 6; i++)
                    SsAct("kc-wait" + i, "等店里认完（第 " + i + " 个 15 秒）", () => true, 15f);
                SsCheck("kc-found", "认出了公司增强的短刀", (j, s) =>
                {
                    List<string> ids = KnifeSlots.DevForeignIds();
                    s.Add("认出 " + ids.Count + " 把");
                    j.Want(GameBridge.DevBackgroundDone, "认完了", GameBridge.DevScanState);
                    j.Want(ids.Contains(KcDagger), "名单里有公司增强的短刀", "没有");
                });
                AddKnifeCorpForge("setup");

                SsCheck("kc-shutter", "开卷帘门那一下给新锻的短刀补改装槽", (j, s) =>
                {
                    KnifeSlots.OnShutterOpened();
                    int with = 0;
                    foreach (GameItem it in EmporiumEntry.Instance.GetAllItems())
                        if (it != null && it.identifier == KcDagger && KnifeSlots.IsKnife(it)) with++;
                    s.Add("短刀 " + KcDaggers() + " 把，有改装槽的 " + with);
                    j.Want(with == KcDaggers() && with > 0, "每把短刀都有改装槽", with + " 把");
                });
            }
            else
            {
                if (suite == "knifecorp-again")
                    SsCheck("kc-kept", "读档后装着金属锭的短刀还在", (j, s) =>
                    {
                        int kept = 0;
                        foreach (GameItem it in EmporiumEntry.Instance.GetAllItems())
                            if (it != null && it.identifier == KcDagger && KnifeSlots.ModsOf(it) == MeleeMod.Ingot) kept++;
                        s.Add("装着金属锭的短刀 " + kept + " 把，短刀一共 " + KcDaggers() + " 把");
                        j.Want(kept == 1, "刀和金属锭读档后都在（1095）", kept + " 把");
                    });
                AddKnifeCorpForge(suite == "knifecorp" ? "load" : "again");
                if (suite == "knifecorp")
                    SsCheck("kc-ingot", "读档后的短刀有改装槽，装一块金属锭", (j, s) =>
                    {
                        GameItem knife = null;
                        foreach (GameItem it in EmporiumEntry.Instance.GetAllItems())
                            if (it != null && it.identifier == KcDagger && KnifeSlots.IsKnife(it)) { knife = it; break; }
                        j.Want(knife != null, "有一把带改装槽的短刀", "没有");
                        if (knife == null) return;
                        string w;
                        bool put = Put(knife, 0, GameBridge.DevStoreGive("metal_ingot", out w));
                        j.Want(put && KnifeSlots.ModsOf(knife) == MeleeMod.Ingot, "金属锭装得进", "装不进 " + w);
                    });
            }
            AddKnifeCorpSave();
            SsAct("kc-end", "收尾", () => { KeepAfterLeave = false; return true; }, 0.5f);
        }
    }
}
#endif
