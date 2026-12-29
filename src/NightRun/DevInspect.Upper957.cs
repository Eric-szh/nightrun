#pragma warning disable CS0618
#if !NR_RELEASE
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static string U9Line(string s) { ProbeLog.Line("[upper957] " + s); return s; }

        private static bool U9IsSecond(RouteNode n)
        {
            return n != null && n.Layout != null && (n.Layout.Origin ?? n.Layout).Map[1] == Sites.UpperSite.Group("med_core").Layouts[1].Map[1];
        }


        private static bool U9Stocked(RouteNode n) { return n.Boxes != null && n.Boxes.Count > 1 && n.Boxes[0].Count > 0 && n.Boxes[1].Count > 0; }

        private static Container U9Box(Battle b, int x, int y) { return b == null ? null : b.Containers.FirstOrDefault(c => c.Pos == new Pos(x, y)); }

        private static bool U9Search(int x, int y)
        {
            Battle b = RunSession.Current;
            Container box = U9Box(b, x, y);
            if (box == null) return Fail("(" + x + "," + y + ") 没有箱子");
            if (!GtPutNear(b, box.Pos)) return Fail("箱子旁边没有空格");
            string why;
            return GtDo(b, BattleAction.Search(box.Id), out why) || Fail("搜不了：" + why);
        }

        private static string U9Check(string kindKey, bool vault)
        {
            if (!LootWindow.IsOpen) return U9Line("不对：箱子窗口没开");
            List<GameItem> items = LootWindow.DevItems();
            List<string> ids = items.ConvertAll(i => LootWindow.Src(i));
            SiteLootTable t = RoomThemes.Get(UpperStorage.ThemeMed).VaultTable;
            int hot = ids.Count(id => t.TierOf(id) >= (int)LootTier.Hot);
            string want = Loc.T("nightrun.boxkind." + kindKey);

            int real = ids.Count(id => id != "junk" && id != "glass_shard" && id != "empty_beer_bottle" && id != "system_module_ruined");
            bool goods = vault ? real >= 1 && hot == real : hot < 4;
            bool ok = goods && LootWindow.DevTitle == want;
            return U9Line((ok ? "对" : "不对") + "：" + (vault ? "保险柜" : "药柜") + " " + ids.Count + " 件（" + string.Join("、", ids.ToArray()) + "），其中抢手货以上 " + hot
                + "；窗口标题「" + LootWindow.DevTitle + "」，应是「" + want + "」");
        }

        private static string U9Tip(int x, int y, string kindKey)
        {
            LootWindow.Close();
            BattleView.DevHover(x, y);
            string tip = (BattleView.DevHoverInfo ?? "").Replace("<b>", "").Replace("</b>", "");
            string want = Loc.T("nightrun.boxkind." + kindKey);
            return U9Line((tip.StartsWith(want) ? "对" : "不对") + "：指着 (" + x + "," + y + ") 的说明框「" + tip.Replace("\n", " / ") + "」，第一行应是「" + want + "」");
        }

        private static void AddUpper957Steps()
        {
            _room = "upper957";
            MCheck("u9-go", "出发去上层区，抽到医疗区主题房第二张图", () =>
            {
                _room = "route";
                _roomOk = false;
                AmResetSwitches();
                RunSession.DevDenSeen = true;
                for (int attempt = 0; attempt < 80; attempt++)
                {
                    RunSession.DevAbandonRoom();
                    RunSession.DevCloseCapture();
                    if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                    RunSession.DevSetChallenge(TargetBoard.ById(Sites.UpperId), new string[0]);
                    if (!RunSession.DevGo(Sites.UpperId)) return "不对：出发不了（上层区没开？）";
                    _gtRoute = RunSession.DevRoute;
                    _gtMed = UaNode(UpperStorage.ThemeMed);
                    if (_gtMed >= 0 && U9IsSecond(_gtRoute.Nodes[_gtMed]) && U9Stocked(_gtRoute.Nodes[_gtMed])) { Refill(); return U9Line("对：第 " + (attempt + 1) + " 趟抽到，医疗区主题房 #" + _gtMed); }
                }
                return U9Line("不对：出发 80 趟没抽到医疗区主题房第二张图");
            });
            _steps.Add(new Step
            {
                Slug = "u9-vault", Name = "刷开隔间门，搜中间的保险柜", Pause = 25f,
                Look = "隔间门开着，人在门里，箱子窗口标题写“隔间保险柜”，格子里全是抢手货（针剂、手术工具这类）",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    _room = "med_vault";
                    string spawnWhy;
                    if (RunSession.DevSpawnInPocket(KeyCards.Ids[2], out spawnWhy) == null) return Fail("医疗卡生成不了：" + spawnWhy);
                    if (!RunSession.DevEnterAny(_gtMed)) return Fail("进不了医疗区主题房");
                    Battle b = RunSession.Current;
                    Door door = b.Doors.FirstOrDefault(d => d.CardDept == 2);
                    if (door == null) return Fail("房里没有医疗部门的卡门");
                    if (b.Player.Keys[2] < 1) b.Player.Keys[2] = 1;
                    if (!GtPutNear(b, door.Pos)) return Fail("门旁边没有空格");
                    string why;
                    if (!GtDo(b, BattleAction.Swipe(door.Id, 2), out why)) return Fail("刷不了：" + why);
                    return U9Search(15, 1);
                },
                Check = () => U9Check("med_vault", true)
            });
            MCheck("u9-vault-tip", "指着保险柜", () => U9Tip(15, 1, "med_vault"), 1f);
            _steps.Add(new Step
            {
                Slug = "u9-cabinet", Name = "搜左边的药柜", Pause = 8f,
                Look = "箱子窗口标题写“药柜”，格子里是绷带、医疗用品这类常货",
                Stage = () => U9Search(14, 1),
                Check = () => U9Check("med_cabinet", false)
            });
            MCheck("u9-cabinet-tip", "指着药柜", () => U9Tip(14, 1, "med_cabinet"), 1f);
            MCheck("u9-den-back", "还原开关：去没去过贼窝照存档读", () => { RunSession.DevDenSeen = null; return RunSession.DevDenSeen == null ? "对" : "不对"; });
        }
    }
}
#endif
