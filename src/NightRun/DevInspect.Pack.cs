#if !NR_RELEASE

using System.Collections.Generic;

namespace NightRun
{

    internal static partial class DevInspect
    {
        private static string _pbBefore = "";

        private static void AddPackBarSteps()
        {
            _steps.Add(new Step
            {
                Slug = "pb-long", Name = "整备里六页装备箱、'未携带'十几行：列往上长、放不下的分页，不压'返回''出发'、不出列", Pause = 2f,
                Look = "右边那一列：装备箱六个页按钮、'上次的装备'、'未携带'几行和'下一页（1/N）'，都在'返回''出发'上面；没有字被按钮压住、没有行跑到列外面",
                Stage = () =>
                {
                    if (!GcSetup()) return false;
                    string bad = GcExpand();
                    if (bad != "") return Fail(bad);

                    EmporiumEntry e = EmporiumEntry.Instance;
                    GameItem old = e.afterhourPocketSlotInvBackpack.childItem;
                    if (old != null) old.Destroy();
                    GameItem pack = ModHelper.SpawnItem("backpack_large");
                    if (pack == null) return Fail("大背包生成失败");
                    e.afterhourPocketSlotInvBackpack.TryAcceptAll(pack);
                    _gcMachete.Destroy();
                    GameItem gun;
                    if (!GcPut(GearCase.Of(_gcBox).Slot[0, 0], "nightrun.gun_meridian_rifle", out gun)) return Fail("步枪放不进第 1 页左手");
                    GearCase.SetPage(_gcBox, 0);
                    RunSession.DevPackMissing = new List<string> { "备弹（“巡夜人”战斗步枪）", "备弹（“和平使者”重型冲锋枪）", "备弹（手工手枪）", "备弹（左轮手枪）", "备弹（霰弹枪）", "能量电池（电击枪）", "医疗品", "食物", "水", "小垃圾", "备弹（榴弹发射器）" };
                    RunSession.DevShowPreset("smg=1;shotgun=1;revolver=1");
                    return RunSession.DevOpenPack() || Fail("整备打不开");
                },
                Check = () =>
                {
                    string bad = RunSession.DevPackOverflow();
                    return (bad == "" ? "对" : "不对") + "：" + bad;
                }
            });
            _steps.Add(new Step
            {
                Slug = "pb-note", Name = "再加一大段补齐的回应：回应截短，还是不压按钮、不出列", Pause = 2f,
                Look = "右边那一列：'补齐装备'下面一段黄字，写不下的以省略号收尾，没有压到'返回''出发'",
                Stage = () =>
                {
                    RunSession.DevPackNote(string.Join("\n", new[] { "空间不足，未能带上：“和平使者”重型冲锋枪、霰弹枪、左轮手枪", "库存里没有：金属探测器、手电筒、医用酒精、局部绷带、止血绷带、普通电子元件、坚果、零嚼、重型手枪弹、12 号霰弹", "第三行", "第四行", "第五行", "第六行", "第七行", "第八行", "第九行", "第十行", "第十一行", "第十二行", "第十三行" }));
                    StoreShelf.RedrawBar();
                    return true;
                },
                Check = () =>
                {
                    string bad = RunSession.DevPackOverflow();
                    return (bad == "" ? "对" : "不对") + "：" + bad;
                }
            });
            _steps.Add(new Step
            {
                Slug = "pb-short", Name = "清单变短、没有回应：列回到原来的高，没有翻页按钮", Pause = 2f,
                Look = "右边那一列：几块都完整，'未携带'没有'下一页'，'返回''出发'在最下面",
                Stage = () =>
                {
                    RunSession.DevPackMissing = null;
                    RunSession.DevPackNote("");
                    RunSession.DevShowPreset("");
                    StoreShelf.RedrawBar();
                    return true;
                },
                Check = () =>
                {
                    string bad = RunSession.DevPackOverflow();
                    return (bad == "" ? "对" : "不对") + "：" + bad;
                }
            });
            _steps.Add(new Step
            {
                Slug = "pb-menu", Name = "整备页开着直接点暂停菜单的'主菜单'（看板 1059）：右栏和长夜别的窗口都收干净", Pause = 8f,
                Look = "主菜单上没有长夜的任何窗口",
                Stage = () =>
                {
                    Ui.DevOverlayOnly = true;
                    StoreShelf.RedrawBar();
                    _pbBefore = Ui.DevLeftovers();
                    EscapeUIManager esc = UnityEngine.Object.FindObjectOfType<EscapeUIManager>();
                    if (esc == null) return Fail("找不到原版暂停菜单（EscapeUIManager）");
                    esc.OnMainMenu();
                    return true;
                },
                Check = () =>
                {
                    bool atMenu = MainMenuUIController.Instance != null;
                    string left = Ui.DevLeftovers();
                    Ui.DevOverlayOnly = false;
                    bool ok = atMenu && left == "" && _pbBefore.Contains("nightrun_shelfbar") && !StoreShelf.IsOpen && !RunSession.Active;
                    return (ok ? "对" : "不对") + "：回主菜单前露着 " + _pbBefore + "；现在在主菜单 " + atMenu + "，还露着 '" + left + "'，库存开着 " + StoreShelf.IsOpen + "，夜行中 " + RunSession.Active;
                }
            });
        }
    }
}
#endif
