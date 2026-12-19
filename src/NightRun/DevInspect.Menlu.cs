#if !NR_RELEASE
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static GameItem _mlItem;
        private static string _mlSite;
        private static int _mlNight;

        private static GameItem MlSpawn()
        {
            GameItem it = GameBridge.SpawnById(MenluItem.Id);
            if (it != null) GameBridge.DevToGround(it);
            return it;
        }

        private static void AddMenluSteps()
        {
            _room = "menlu";
            KeepAfterLeave = true;

            _steps.Add(new Step
            {
                Slug = "ml-knock", Name = "进一间房，打晕全部（几率设成必掉），缴获里有门路",
                Look = "缴获窗口里有门路",
                Stage = () =>
                {
                    LayoutEntry e = LayoutCatalog.All().First(x => x.Site == LayoutCatalog.DenSite && BoxLoot.Marks(x.Layout).Contains(true));
                    BattleView.DevReset();
                    if (!RunSession.DevJump(e, true) || RunSession.Current == null) return Fail("进不了房间");
                    Battle b = RunSession.Current;
                    foreach (Unit u in b.Units) if (!u.IsAlly) u.Body = BodyState.Unconscious;
                    int was = RunSession.Config.MenluKnockoutPct;
                    RunSession.Config.MenluKnockoutPct = 100;
                    try
                    {
                        if (CaptureWindow.IsOpen) RunSession.DevCloseCapture();
                        if (!RunSession.DevOpenCapture(b)) return Fail("缴获窗口没开出来");
                    }
                    finally { RunSession.Config.MenluKnockoutPct = was; }
                    return true;
                },
                Check = () =>
                {
                    int n = CaptureWindow.DevItems().Count(it => it != null && it.identifier == MenluItem.Id);
                    int want = RunSession.Current.Units.Count(u => Menlu.Spared(u));
                    RunSession.DevCloseCapture();
                    return (n > 0 && n == want ? "对" : "不对") + "：打晕 " + want + " 个，缴获里门路 " + n + " 件";
                }
            });
            MCheck("ml-box", "核心房目标箱另掷一次（几率设成必掉）", () =>
            {
                Route route = RunSession.DevRoute;
                if (route == null) return "不对：没有路线";
                RouteNode node = route.Nodes.FirstOrDefault(n => n.Boxes != null && BoxLoot.Marks(n.Layout).Contains(true));
                if (node == null) return "不对：这间房没有目标箱";
                node.Core = true;
                var cfg = new RulesConfig { MenluTargetBoxPct = 100 };
                int added = Menlu.AddToTargetBoxes(route, MenluItem.Id, new Rng(1), cfg);
                bool has = node.Boxes.Any(bx => bx.Exists(x => x.Id == MenluItem.Id));
                int again = Menlu.AddToTargetBoxes(route, MenluItem.Id, new Rng(1), cfg);
                return (added > 0 && has && again == 0 ? "对" : "不对") + "：放了 " + added + " 件，再掷一次又放 " + again;
            });
            _steps.Add(new Step { Slug = "ml-home", Name = "丢下房间回店", Shot = false, Pause = 4f, Stage = () => { RunSession.DevAbandonRoom(); if (RunSession.Active) ModHelper.ReturnFromAfterhour(false); return true; } });
            MCheck("ml-wait", "回到店里了", () => RunSession.Active ? "不对：还没回到店里" : "对");

            MCheck("ml-item", "造一件门路：放得下、挂着双击、名字和提示", () =>
            {
                _mlItem = MlSpawn();
                if (_mlItem == null) return "不对：生成不了";
                string tip = GameBridge.DevTooltipText(_mlItem);
                bool ok = _mlItem.parentInventory != null && MenluItem.Has(_mlItem) && _mlItem.name == Loc.T("nightrun.menlu.name") && tip.Contains(Loc.T("nightrun.menlu.hint"));
                return (ok ? "对" : "不对") + "：" + _mlItem.name + "，挂上了 " + MenluItem.Has(_mlItem) + "；" + tip;
            });
            _steps.Add(new Step
            {
                Slug = "ml-window", Name = "双击：弹出排班窗口",
                Look = "标题'排班'，上面一排'今晚、明晚、第 3 晚…'，每个开放的地点一行 5 格；开的青框亮字'开放'，不开的是按钮'不开放'；下面'关闭'；字不出格、窗口不出屏",
                Stage = () =>
                {
                    if (_mlItem == null) return Fail("没有门路");
                    _mlItem.onActivateSlotItemFunc(_mlItem, null, null);
                    return MenluWindow.IsOpen || Fail("窗口没打开");
                },
                Check = () =>
                {
                    int want = TargetBoard.Cards.Count(c => c.Open);
                    bool ok = MenluWindow.DevTexts.Count == want;
                    return (ok ? "对" : "不对") + "：" + MenluWindow.DevTexts.Count + " 行（开放的地点 " + want + "）：" + string.Join("；", MenluWindow.DevTexts.ToArray());
                }
            });
            _steps.Add(new Step
            {
                Slug = "ml-use", Name = "点一个不开放的格子：那一晚开，门路用掉",
                Look = "刚才点的那一格变成'开放'，别的'不开放'不再是按钮",
                Stage = () =>
                {
                    _mlSite = null;
                    foreach (LocationCard c in TargetBoard.Cards.Where(c => c.Open))
                    {
                        bool[] open = TargetBoard.Nights(c);
                        for (int i = 0; i < open.Length && _mlSite == null; i++)
                            if (!open[i]) { _mlSite = c.Id; _mlNight = i; }
                        if (_mlSite != null) break;
                    }
                    if (_mlSite == null) return Fail("5 晚里没有不开的格子");
                    return MenluWindow.Use(_mlSite, _mlNight) || Fail("没改成");
                },
                Check = () =>
                {
                    bool open = TargetBoard.Nights(TargetBoard.ById(_mlSite))[_mlNight];
                    bool gone = _mlItem.parentInventory == null;
                    bool again = MenluWindow.Use(_mlSite, _mlNight);
                    bool ok = open && gone && !again && !MenluWindow.DevTexts.Any(t => t.Contains("*"));
                    return (ok ? "对" : "不对") + "：" + _mlSite + " 第 " + _mlNight + " 晚开着 " + open + "，门路没了 " + gone + "，还能再点 " + again;
                }
            });
            MCheck("ml-went", "今晚出过门：今晚那一列点不了；关上窗口不扣", () =>
            {
                TargetBoard.DevResetSchedule();
                MenluItem.NoteDeparted();
                GameItem it = MlSpawn();
                if (it == null) return "不对：生成不了";
                MenluWindow.Open(it);
                string closed = TargetBoard.Cards.Where(c => c.Open && !TargetBoard.Nights(c)[0]).Select(c => c.Id).FirstOrDefault();
                bool used = closed != null && MenluWindow.Use(closed, 0);
                bool starred = MenluWindow.DevTexts.Any(t => t.Split('｜')[1].Split(' ')[0].EndsWith("*"));
                MenluWindow.Close();
                bool kept = it.parentInventory != null;
                it.Destroy();
                MenluItem.DevForgetOut();
                return (closed != null && !used && !starred && kept ? "对" : "不对") + "：今晚不开的 " + closed + "，点成了 " + used + "，今晚列还有按钮 " + starred + "，门路还在 " + kept;
            });
            MCheck("ml-wild", "王尔德处买一件：送到店里，下次涨价", () =>
            {
                NetworkUpgrade nu = ModHelper.GetNetworkUpgrade(WildMenlu.UpgradeId);
                if (nu == null) return "不对：人脉面板里没登记这一条";
                WildMenlu.Sync();
                int before = (int)nu.cost;
                List<GameItem> got = WildMenlu.DevBuy();
                int after = (int)nu.cost;
                bool ok = got != null && got.Count == 1 && got[0].parentInventory != null && after > before && nu.state == 1;
                if (got != null) foreach (GameItem it in got) it.Destroy();
                return (ok ? "对" : "不对") + "：价钱 " + before + " → " + after + "，状态 " + nu.state;
            });
            _steps.Add(new Step
            {
                Slug = "ml-panel", Name = "王尔德面板：门路那一条", Pause = 1f,
                Look = "人脉面板'夜行'一块里有门路一条，格子不是空白；右边是'门路'、说明、解锁按钮和价钱，字不出格",
                Stage = () =>
                {
                    MenluWindow.Close();
                    bool shown, enabled; string text;
                    WildNetworkUI.Open(true);
                    if (!CalmSelectId(WildMenlu.UpgradeId, out shown, out enabled, out text)) return Fail("面板里没有门路那一条");
                    UnityEngine.Canvas.ForceUpdateCanvases();
                    UnityEngine.Object.FindObjectOfType<WildNetworkFrame>().scroll.verticalNormalizedPosition = 0f;
                    ProbeLog.Line("[门路] 面板：" + text);
                    return shown || Fail("没有解锁按钮：" + text);
                }
            });
            MCheck("ml-panel-close", "关面板", () => { WildNetworkUI.Close(); return "对"; });
            MCheck("ml-done","收尾", () => { TargetBoard.DevResetSchedule(); return "对"; });
        }
    }
}
#endif
