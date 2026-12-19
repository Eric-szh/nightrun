
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

#if !NR_RELEASE

namespace NightRun
{
    internal static partial class DevInspect
    {




        private static void AddGearFoldSteps()
        {
            bool saved = false;
            BsStep("gf-setup", "目标板：打开背包，装备窗口展开", () =>
            {
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                saved = GearFold.Folded;
                GearFold.Set(false, "测试开头");
                GearDrag.DevPlace(null);
                return BdDo(0, "摆出目标板", "goto board") && BdDo(0, "背包先收起", "bag collapse") && BdDo(0, "在目标板按背包键", "key bag");
            }, 2.0f);
            GfShot("gf-board-open", "目标板：装备窗口展开", "左侧两列三行（左手、右手 / 护甲、护甲 / 辅助、辅助），标题栏上有收起按钮；不压目标板和地面窗口", false);

            BsStep("gf-fold", "点标题栏的收起按钮", () => GfClick(GearFold.FoldButton, "收起按钮"), 1.0f);
            GfShot("gf-board-folded", "目标板：收起", "左侧边一根竖条写着'装备'；底边左边空出来", true);

            BsStep("gf-bag-off", "收起背包", () => BdDo(0, "背包收起", "bag collapse"), 1.0f);
            GfShot("gf-bag-off-shot", "背包收起", "装备窗口和竖条都没有", null);
            BsStep("gf-bag-on", "再打开背包", () => BdDo(0, "背包打开", "bag open"), 1.0f);
            GfShot("gf-bag-on-shot", "背包再打开", "还是竖条，窗口没自己弹出来", true);

            BsStep("gf-reopen", "关掉装备窗口、设置从文件重读，再开", () =>
            {
                GearWindow.DevCloseLikeLeave();
                GearFold.DevReload();
                if (!GearFold.Folded) return Fail("从设置文件重读后不是收起");
                GearWindow.DevReopen();
                return BdDo(0, "背包收起", "bag collapse") && BdDo(0, "背包打开", "bag open");
            }, 2.0f);
            GfShot("gf-reopened", "重开以后", "记得收起，只有竖条", true);

            BsStep("gf-gun", "展开，右手拿霰弹枪", () =>
            {
                if (!GfClick(GearFold.TabButton, "竖条")) return false;
                string why;
                return RunSession.DevHoldGunId("shotgun", "“壁垒”霰弹枪", out why) || Fail("右手拿不上霰弹枪：" + why);
            }, 2.0f);
            GfShot("gf-board-gun", "目标板：手里拿大枪", "装备窗口那一列变宽，目标板往右让开、不叠、不出屏", false);

            BsStep("gf-room", "进营地的房间，打开背包", () =>
            {
                string slug = RoomSlug();
                if (slug == null) return Fail("没有营地的房");
                return BdDo(0, "进房间", "goto room " + slug + " arm=1") && BdDo(0, "背包打开", "bag open");
            }, 2.0f);
            GfShot("gf-battle-open", "战斗里展开", "左侧展开的装备窗口盖住地图左边一条；底栏只让地面窗口，不顶到上面去", false);
            BsStep("gf-room-fold", "战斗里点收起按钮", () => GfClick(GearFold.FoldButton, "收起按钮"), 1.0f);
            GfShot("gf-battle-folded", "战斗里收起", "左侧竖条，地图左边露出来", true);

            BsStep("gf-route", "离开房间到路线图，打开背包", () =>
            {
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                return BdDo(0, "回路线图", "goto route") && BdDo(0, "背包打开", "bag open");
            }, 2.0f);
            GfShot("gf-route-folded", "路线图上收起", "左侧竖条", true);
            BsStep("gf-route-unfold", "路线图上点竖条标题栏里的箭头", () => GfClick(GearFold.TabArrow, "竖条的箭头"), 1.5f);
            GfShot("gf-route-open", "路线图上展开", "左侧两列三行，不出屏", false);


            BsStep("gf-summary", "装备窗口展开着时开结算窗口", () =>
            {
                if (GearFold.Folded) return Fail("开结算前应该是展开的");
                return RunSession.DevStage("summary", 1) || Fail("摆不出结算窗口");
            }, 2.5f);
            GfShot("gf-summary-shot", "结算窗口开着", "左侧只剩竖条，结算窗口的标题和左栏没被压住", true);
            BsStep("gf-summary-unfold", "结算时点竖条", () => GfClick(GearFold.TabButton, "竖条"), 1.0f);
            GfShot("gf-summary-open", "结算时手动展开", "装备窗口展开在左侧", false);
            BsStep("gf-summary-fold", "结算时再收起，然后关掉结算窗口", () => GfClick(GearFold.FoldButton, "收起按钮"), 1.0f);
            BsStep("gf-summary-close", "关掉结算窗口", () => { SummaryView.Close(); return true; }, 1.5f);
            GfShot("gf-summary-closed", "结算关掉以后", "回到开结算前的样子：展开（结算里点的收起不记）", false);

            BsStep("gf-end", "收尾：收起状态还原", () => { GearFold.Set(saved, "测试收尾"); return true; }, 0.5f);
        }





        private static bool GfClick(MachineryButton b, string what)
        {
            EventSystem es = EventSystem.current;
            RectTransform rt = b != null ? b.rectTransform : null;
            if (es == null || rt == null) return Fail(what + "：按钮没建");
            Canvas c = rt.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
            Vector2 pos = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(new Vector3(b.widthPixels / 2f, -b.heightPixels / 2f, 0f)));
            var ped = new PointerEventData(es) { position = pos };
            var hits = new List<RaycastResult>();
            es.RaycastAll(ped, hits);
            GameObject top = hits.Count > 0 ? hits[0].gameObject : null;
            if (top == null || !top.transform.IsChildOf(rt))
                return Fail(what + "：中心 " + BsV(pos) + " 最上面是 " + (top != null ? DevLayoutExport.DevPath(top.transform, 3) : "空") + "，不是这个按钮");
            bool done = b.Select();
            _index.AppendLine("    点" + what + "：中心最上面是它，Select " + (done ? "做了" : "没做"));
            return done || Fail(what + "：Select 没做");
        }


        private static void GfShot(string slug, string name, string look, bool? folded)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look, Pause = 0.6f, NoOverlay = true,
                Stage = () => true,
                Check = () =>
                {
                    PixelWindow gear = GearWindow.DevWindow, tab = GearFold.Tab;
                    bool g = gear != null && gear.IsVisible(), t = tab != null && tab.IsVisible();
                    bool ok = g == (folded == false) && t == (folded == true);
                    string s = "窗口" + (g ? "显示" : "藏着") + "，竖条" + (t ? "显示" : "藏着") + "，记着" + (GearFold.Folded ? "收起" : "展开");
                    PixelWindow shown = g ? gear : t ? tab : null;
                    if (shown != null)
                    {
                        string box;
                        bool outside = BagDock.DevOutOfCanvas(shown, out box);
                        PixelWindow bag = BagDock.Bag;
                        bool over = false;
                        if (bag != null && bag.IsVisible())
                        {
                            RectTransform a = shown.rectTransform, b = bag.rectTransform;
                            Vector2 p = a.anchoredPosition, q = b.anchoredPosition;
                            over = p.x < q.x + bag.widthPixels * b.localScale.x - 0.5f && p.x + shown.widthPixels > q.x + 0.5f
                                   && p.y - shown.heightPixels < q.y - 0.5f && p.y > q.y - bag.heightPixels * b.localScale.y + 0.5f;
                        }
                        ok = ok && !outside && !over;
                        s += "；左上角 " + BsV(shown.rectTransform.anchoredPosition) + " " + shown.widthPixels + "×" + shown.heightPixels
                             + (over ? "，压住了地面窗口" : "，不压地面窗口") + (outside ? "，出屏了" : "，在画布里") + "；" + box;
                    }
                    return (ok ? "对" : "不对") + "：" + s;
                }
            });
        }
    }
}
#endif
