#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static List<FtTrip> EsTrips()
        {
            var t = new List<FtTrip>();

            t.Add(new FtTrip { Id = "e-shed-ins", Way = FtWay.Shed, Insured = true, Perk = Perks.Shed });
            t.Add(new FtTrip { Id = "e-shed-b", KitB = true, Way = FtWay.Shed, Perk = Perks.Shed });

            t.Add(new FtTrip { Id = "e-shed-fight", Way = FtWay.Shed, Perk = Perks.Shed, Fight = true });
            t.Add(new FtTrip { Id = "e-abandon0-ins", Way = FtWay.AbandonAtOnce, Insured = true });

            t.Add(new FtTrip { Id = "e-abandon0-ground", Plot = "ground0", At = FtRat, Way = FtWay.AbandonAtOnce });


            t.Add(new FtTrip { Id = "e-taken-ext", Plot = "taken", At = FtDen, Way = FtWay.Extract });
            t.Add(new FtTrip { Id = "e-taken-abandon", Plot = "taken", At = FtDen, Way = FtWay.Abandon });
            t.Add(new FtTrip { Id = "e-taken-shed", Plot = "taken", At = FtDen, Way = FtWay.Shed, Perk = Perks.Shed });

            t.Add(new FtTrip { Id = "e-hall0-shed", Plot = "hall0", At = FtRat, Way = FtWay.Shed, Perk = Perks.Shed });

            t.Add(new FtTrip { Id = "e-menu-room", Way = FtWay.MenuRoom });

            t.Add(new FtTrip { Id = "e-thief-ext", Plot = "thief", At = FtDen, Way = FtWay.Extract });
            t.Add(new FtTrip { Id = "e-thief-down", Plot = "thief", At = FtDen, Way = FtWay.Down });

            t.Add(new FtTrip { Id = "e-keeps-down-ins", Plot = "keeps", At = FtRat, Way = FtWay.Down, Insured = true });

            t.Add(new FtTrip { Id = "e-boxgun-down", Plot = "boxgun", At = FtRat, Way = FtWay.Down });

            t.Add(new FtTrip { Id = "e-kit-bag", Plot = "kit-bag", At = FtRat, Way = FtWay.Extract });
            t.Add(new FtTrip { Id = "e-kit-ground", Plot = "kit-ground", At = FtRat, Way = FtWay.Extract });
            t.Add(new FtTrip { Id = "e-kit-other", Plot = "kit-other", At = FtRat, Way = FtWay.Extract });

            t.Add(new FtTrip { Id = "e-pass", Plot = "pass", At = FtRat, Way = FtWay.Extract });

            t.Add(new FtTrip { Id = "e-direct", Plot = "direct", At = FtRat, Way = FtWay.Direct });
            t.Add(new FtTrip { Id = "e-after-direct", Plot = "plain", At = FtRat, Way = FtWay.Extract });

            t.Add(new FtTrip { Id = "e-dose", Way = FtWay.Dose, Capture = true });

            t.Add(new FtTrip { Id = "e-honed-out", Plot = "plain", At = FtRat, Way = FtWay.Extract });
            t.Add(new FtTrip { Id = "e-honed-case", Plot = "plain", At = FtRat, Way = FtWay.Extract });
            t.Add(new FtTrip { Id = "e-honed-skip", Way = FtWay.Skip });

            string[] crate = { "原处", "店里", "储藏区" };
            string[] all = { "原处", "店里", "储藏区", "临时储藏区" };
            foreach (var r in new[] { new { Id = "crate", No = crate }, new { Id = "none", No = all }, new { Id = "bay", No = new[] { "原处", "店里" } } })
            {
                t.Add(new FtTrip { Id = "e-try-" + r.Id + "-ext", Way = FtWay.Extract, Refuse = r.No });
                t.Add(new FtTrip { Id = "e-try-" + r.Id + "-down", Way = FtWay.Down, Refuse = r.No });
            }

            t.Add(new FtTrip { Id = "e-throw-equipped", Way = FtWay.Extract, ThrowAt = "回店|Pockets|店里" });


            t.Add(new FtTrip { Id = "e-route-crate-direct", Way = FtWay.Direct, Refuse = crate });
            t.Add(new FtTrip { Id = "e-route-none-direct", Way = FtWay.Direct, Refuse = all });

            foreach (var f in new[] { new { Id = "store", No = (string[])null }, new { Id = "crate", No = crate }, new { Id = "none", No = all } })
                t.Add(new FtTrip { Id = "e-fallen-" + f.Id, Plot = "plain", At = FtRat, Way = FtWay.Extract, Refuse = f.No, DropAt = "回店|Ledger", DropKey = "背包里-自己的螺丝刀" });
            t.Add(new FtTrip { Id = "e-throw-fallen", Plot = "plain", At = FtRat, Way = FtWay.Extract, ThrowAt = "回店|Machines|店里", DropAt = "回店|Ledger", DropKey = "背包里-自己的螺丝刀" });

            t.Add(new FtTrip { Id = "e-remains-ext", Plot = "remains", At = FtRat, Way = FtWay.Extract });

            t.Add(new FtTrip { Id = "e-crate-a", Way = FtWay.Extract, Refuse = crate });
            t.Add(new FtTrip { Id = "e-crate-b", Way = FtWay.Extract, Refuse = crate });
            return t;
        }





        private static List<FtTrip> EsFailTrips()
        {
            string[] none = { "画窗口", "只有按钮的窗口" };
            var list = new List<FtTrip>
            {

                new FtTrip { Id = "f-lose", Way = FtWay.Down, FailKey = "背包里-搜到的坚果", Fail = new[] { "Wounds" } },

                new FtTrip { Id = "f-blocks", Way = FtWay.Extract, Fail = new[] { "结果", "伤势", "声望", "枪械保养", "Rep" } },
                new FtTrip { Id = "f-window", Way = FtWay.Extract, Fail = new[] { "画窗口" } },
                new FtTrip { Id = "f-step", Way = FtWay.Down, Insured = true, Fail = new[] { "Summary" } },
                new FtTrip { Id = "f-none-ext", Way = FtWay.Extract, Fail = none },
                new FtTrip { Id = "f-none-down", Way = FtWay.Down, Insured = true, Fail = none },

                new FtTrip { Id = "f-none-half", Way = FtWay.Extract, Fail = new[] { "窗口画到一半", "窗口画到一半" } },

                new FtTrip { Id = "f-tail", Way = FtWay.Extract, Fail = new[] { "窗口画完以后" } },

                new FtTrip { Id = "f-rep", Way = FtWay.Down, Insured = true, Fail = new[] { "算声望" } },
                new FtTrip { Id = "f-rep-give", Way = FtWay.Down, Insured = true, Fail = new[] { "交给原版" } },
            };


            string[] sites = TripMoments.All.Where(m => m.GuardOwn).SelectMany(m => m.Steps).Where(s => s.Owner != null).Select(s => s.Owner).Distinct().ToArray();
            foreach (string site in sites)
                list.Add(new FtTrip
                {
                    Id = "f-moment-" + site.Replace("nightrun.", ""), Plot = "plain", At = site, Way = FtWay.Extract, FailFromGo = true,
                    Fail = TripMoments.All.Where(m => m.GuardOwn).SelectMany(m => m.Steps).Where(s => s.Owner == null || s.Owner == site).Select(s => "时机 " + s.Id).ToArray()
                });
            return list;
        }


        private static void EsFailed(FtTrip t)
        {
            if (t.Fail == null && t.FailKey == null) return;
            FtNeed(RunSession.DevFailAt.Count == 0, "没走到要出错的地方：" + string.Join("、", RunSession.DevFailAt.ToArray()));
            RunSession.DevFailAt.Clear();
            RunSession.DevFailOn = null;
            if (t.Fail != null && !t.Fail.Contains("Rep") && !t.Fail.Contains("时机 remains.settle"))
                FtNeed(EsRemains != null, "这趟结束没记前辈遗骸");
            if (t.Id.StartsWith("f-rep"))
            {
                int won = RunSession.DevRepWon(Factions.BlackMarket), gave = RunSession.DevRepAppliedFor(Factions.BlackMarket);
                FtNeed(won == (t.Id == "f-rep" ? 0 : 3) && gave == 0, "黑市算出来 " + won + "、交给原版 " + gave);
            }
            if (t.FailKey == null) return;
            GameItem it = Ft(t.FailKey);
            FtNeed(it != null && !FtDead(it) && it.parentInventory == null, "丢不掉的那件该被拿出格子，现在在 " + (it == null ? "没有这件" : FtDead(it) ? "销毁了" : GameBridge.WhereIs(it) ?? "别处"));
            if (it != null && !FtDead(it)) it.Destroy();
        }





        private static List<FtTrip> EsKeepTrips()
        {
            return new List<FtTrip>
            {
                new FtTrip { Id = "k-down", Plot = "theft", At = FtScav, Way = FtWay.Down },
                new FtTrip { Id = "k-menu", Plot = "theft", At = FtScav, Way = FtWay.MenuRoom },
                new FtTrip { Id = "k-down-ins", Plot = "theft", At = FtScav, Way = FtWay.Down, Insured = true },
            };
        }

        private const string EsKeepSource = "zz_keep";

        private static GameItem _esProbe;


        private static void EsKeepRegister(FtTrip t)
        {
            if (!t.Id.StartsWith("k-")) return;
            ModRegistry.Remove(EsKeepSource);
            var reg = ModHelper.Lookup<Action<string, string, Func<GameItem, bool>>>(NightRunMod.Id, "register_keepsake");
            FtNeed(reg != null, "取不到 register_keepsake");
            if (reg == null) return;
            GameItem tool = Ft("背包里-自己的螺丝刀");
            long all = Aftermath.CarriedValue();
            reg(EsKeepSource, "layer", it => it == tool);
            long less = Aftermath.CarriedValue();
            FtNeed(tool != null && all - less == GameBridge.Worth(tool) && all > less, "说留的该不计入保费：原来 " + all + "，登了 " + less);
            reg(EsKeepSource, "layer", it =>
            {
                if (it == Ft("手-右-自己的匕首")) throw new InvalidOperationException("故意出错（无人测试预期）");
                return it == Ft("口袋2-搜到的工具箱") || it == Ft("偷的-satchel") || (_esProbe != null && it == _esProbe);
            });
        }


        private static void EsKeptAfterLoad(FtTrip t)
        {
            if (t.Id != "k-menu") return;
            GameItem it = ModHelper.SpawnItem("bandage_item");
            FtNeed(it != null && !ModRegistry.Keeps(it), "没点名的不该留");
            _esProbe = it;
            FtNeed(it != null && ModRegistry.Keeps(it), "读档以后登记的函数该还在");
            _esProbe = null;
            if (it != null) it.Destroy();
            ModRegistry.Remove(EsKeepSource);
        }


        private static void EsKept(FtTrip t)
        {
            if (!t.Id.StartsWith("k-down")) return;
            EsLooseMerge();
            GameItem box = Ft("口袋2-搜到的工具箱"), tool = Ft("背包里-自己的螺丝刀"), sat = Ft("偷的-satchel");
            foreach (GameItem it in new[] { box, sat }) FtNeed(it != null && !FtDead(it) && !FtOutside(it), "说留的该在店里：" + (it == null ? "没有这件" : it.identifier + (FtDead(it) ? " 没了" : " 在 " + GameBridge.WhereIs(it))));
            FtNeed(box != null && tool != null && !FtDead(tool) && GameBridge.Kids(box, "工具箱里").Contains(tool), "工具箱里自己的螺丝刀该还在里面");
            foreach (string k in new[] { "偷的-fridge", "偷的-red_beer" }) FtNeed(Ft(k) == null || FtDead(Ft(k)), k + " 没说留，该丢掉");
            GameItem knife = Ft("手-右-自己的匕首");
            FtNeed(knife != null && FtDead(knife) == !t.Insured, "函数抛错的那件当不留：没投保该丢，投保照旧跟着回店");
            FtNeed(RunSession.DevHomeStolen > 0 && RunSession.DevTheftRep < 0, "留住了偷来的挎包，声望该扣：偷价 " + RunSession.DevHomeStolen + "，扣 " + RunSession.DevTheftRep);
            FtLine("留住|" + t.Id + "|偷价 " + RunSession.DevHomeStolen + "|扣 " + RunSession.DevTheftRep + "|提示 " + string.Join("／", HomeReturn.DevLastLines.ToArray()));
            ModRegistry.Remove(EsKeepSource);
        }


        private static void EsLooseMerge()
        {
            GameItem a = ModHelper.SpawnItem("bandage_item"), b = ModHelper.SpawnItem("bandage_item");
            BkStack(a, 1);
            BkStack(b, 1);
            string where;
            _bkStacking = true;
            try
            {
                HomeReturn.Send(HomeRoutes.DevPlain, a, x => x.parentInventory == null, out where);
                FtNeed(a.parentInventory != null, "没把第一份绷带放进店里");
                HomeKind k = RunSession.DevSendKeepsake(b);
                FtNeed(a.unitCount == 2 && b.parentInventory == null, "第二份该并进店里那叠：那叠 " + a.unitCount + " 份，这件剩 " + b.unitCount + " 份");
                FtNeed(k == HomeKind.Store, "并进店里那叠该算送到店里，算成 " + k);
                FtLine("并叠|那叠 " + a.unitCount + " 份|这件剩 " + b.unitCount + " 份，没了 " + FtDead(b) + "|算 " + k);
            }
            finally { _bkStacking = false; }
            foreach (GameItem x in new[] { a, b }) if (!FtDead(x)) x.Destroy();
        }


        internal static void EsAfterStep(string where)
        {
            if (_ftTrip == null || _ftTrip.DropAt != where) return;
            GameItem it = Ft(_ftTrip.DropKey);
            bool ok = it != null && GameBridge.DevToGround(it, _ft.Values.Where(x => x != null).ToArray());
            RunSession.EtLine("落地|" + _ftTrip.DropKey + "|" + (ok ? "放到地上" : "放不下"));
            EsDroppedItem = ok ? it : null;
            EtMoved("落地");
        }

        internal static string EsRemains;
        internal static GameItem EsDroppedItem;
        private static int _esRemainsKey = -1;

        private static string EsBlade(FtTrip t) { return t.Plot == null ? "背包里-缠织物的匕首" : "手-右-自己的匕首"; }


        private static void EsKit(FtTrip t)
        {
            EsKeepRegister(t);
            if (t.Id == "e-honed-out" || t.Id == "e-honed-skip")
            {
                GameItem k = Ft(EsBlade(t));
                if (k != null) k.ModifyTag(OreUse.HonedTag, x => x.Enable()); else _ftBad.Add("没有匕首可磨");
            }
            if (t.Id == "e-honed-case")
            {
                string why;
                GameItem k = GameBridge.DevStoreGive("combat_knife", out why);
                _ft["店里-磨过的刀"] = k;
                FtNeed(k != null, "店里放不下磨过的刀：" + why);
                if (k == null) return;
                k.ModifyTag(OreUse.HonedTag, x => x.Enable());
                OreUse.MeleeSpec(k, RunSession.Config);
            }
        }


        private static void EsArm(FtTrip t)
        {
            if (!t.FailFromGo)
            {
                RunSession.DevFailAt.Clear();
                if (t.Fail != null) RunSession.DevFailAt.AddRange(t.Fail);
            }
            if (t.Id.StartsWith("f-rep")) RunSession.DevRoute.Rep.Set("test.f_rep", Factions.BlackMarket, 3, "nightrun.rep.line_ledger", "测试挣的 黑市");
            RunSession.DevFailOn = t.FailKey == null ? null : Ft(t.FailKey);
            HomeReturn.DevRefuse.Clear();
            if (t.Refuse != null) HomeReturn.DevRefuse.UnionWith(t.Refuse);
            HomeReturn.DevThrowAt = t.ThrowAt;

            if (t.Refuse != null || t.ThrowAt != null)
                ProbeLog.Line("[收尾开关] 故意|开|当放不下 " + string.Join("、", t.Refuse ?? new string[0]) + "|抛错 " + (t.ThrowAt ?? "-"));
        }



        private static void AddEndMiddle(FtTrip t)
        {
            string p = t.Id;
            switch (t.Plot)
            {
                case "hall0":

                    FtCheck(p + "-halt", "从入口走向旁边那间，路上被截住", TillHalted, () =>
                    {
                        Route r = RunSession.DevRoute;
                        int e = RouteNet.EntryRef(r.Entry), to = -1;
                        foreach (RouteEdge x in r.Edges) if (x.A == e && x.B >= 0) to = x.B; else if (x.B == e && x.A >= 0) to = x.A;
                        FtNeed(to >= 0, "入口没连房间");

                        foreach (RouteNode n in r.Nodes) if (n.Id == to) n.Done = true;
                        if (to >= 0) FtNeed(AmWalk(to, AmbushKind.Fight), _why);
                    });
                    FtCheck(p + "-hall", "黑屏进过道", TillCorridor, () => FtNeed(RunSession.DevAmbushGo(), "没有停在线上的截住"));
                    FtCheck(p + "-room", "过道里：捡到一件", TillRoom, () =>
                    {
                        FtNeed(RunSession.DevInCorridor && RunSession.Current != null && RunSession.DevRoute.Current < 0, "不在第一段的过道里");
                        if (RunSession.Current == null) return;
                        AmResetSwitches();
                        Ready(RunSession.Current);
                        FtFound("背包里-搜到的坚果", "nuts_metal", Ft("背包-自己的大背包"));
                    });
                    break;
                case "plain":
                    FtCheck(p + "-a", "进第一间，搜到一件，离开", TillRoute, () =>
                    {
                        FtEnter(_ftA);
                        if (RunSession.Current == null) return;
                        FtFound("背包里-搜到的坚果", "nuts_metal", Ft("背包-自己的大背包"));
                        FtDone();
                        FtLeaveRoom();
                        RunSession.DevCloseCapture();
                    });
                    break;
                case "ground0":
                    FtCheck(p + "-a", "站在路线图上，往地上放一件自己的", 0.2f, () =>
                    {
                        FtNeed(RunSession.Active && RunSession.Current == null, "不在路线图上");
                        FtOwn("地上-路线图上放的螺丝刀", "screwdriver", null);
                        FtGround("地上-路线图上放的螺丝刀");
                    });
                    break;
                case "taken":
                case "thief":
                    FtCheck(p + "-a", t.Plot == "thief" ? "进第一间：两个人各夺走一件跑出门" : "进第一间：两个人各夺走一件，不夺回来", TillRoom, () =>
                    {
                        FtEnter(_ftA);
                        List<Unit> foes = FtFoes(2);
                        if (foes == null) return;
                        FtDisarm(foes[0], 1, "手-右-自己的匕首");
                        GameItem gun = Ft("背包里-倒下不丢的左轮");
                        if (gun != null) { RunSession.DevFateTakeAway(gun, foes[1].Id); foes[1].Grabbed = new HeldItem { IsLight = true }; }
                        FtNeed(RunSession.DevDisarmedItem(foes[1].Id) == gun, "左轮没记在他身上");
                        if (t.Plot == "thief") foreach (Unit u in foes.Take(2)) { u.Down = true; u.Escaped = true; }
                        FtDone();
                        BattleView.DevSettle();
                    });
                    if (!t.InRoom) FtCheck(p + "-a2", "离开第一间（夺走的没夺回来）", TillRoute, () => { FtLeaveRoom(); RunSession.DevCloseCapture(); });
                    break;
                case "keeps":
                    FtCheck(p + "-a", "进第一间，地上放一把倒下不丢的左轮，离开", TillRoute, () =>
                    {
                        FtEnter(_ftA);
                        if (RunSession.Current == null) return;
                        FtKeepsake("别的房-倒下不丢的左轮", "revolver", null);
                        FtGround("别的房-倒下不丢的左轮");
                        FtDone();
                        FtLeaveRoom();
                        RunSession.DevCloseCapture();
                    });
                    FtCheck(p + "-b", "进第二间：地上一把左轮，搜到的挎包里一把放地上", TillRoom, () =>
                    {
                        FtEnter(_ftB);
                        if (RunSession.Current == null) return;
                        FtGround("背包里-倒下不丢的左轮");
                        GameItem sat = FtFound("地上-搜到的挎包", "satchel", null);
                        FtKeepsake("地上-挎包里-倒下不丢的左轮", "revolver", sat);
                        BattleView.DevSettle();
                    });
                    break;
                case "remains":

                    FtCheck(p + "-a", "进鼠窝第一间（摆着遗骸）", TillRoom, () =>
                    {
                        _esRemainsKey = RmKey();
                        RmSetKey(0);
                        RunSession.DevRemains = true;
                        FtEnter(_ftA);
                    });

                    FtCheck(p + "-open", "搜开遗骸", TillBox, () => { _roomOk = RunSession.Current != null; string r = RmOpen(); _roomOk = false; FtNeed(r == "", "遗骸搜不开：" + r); });
                    FtCheck(p + "-box", "关上遗骸，离开", TillRoute, () =>
                    {
                        FtNeed(LootWindow.IsOpen, "遗骸窗口没开着");
                        LootWindow.Close();
                        FtDone();
                        FtLeaveRoom();
                        RunSession.DevCloseCapture();
                    });
                    break;
                case "boxgun":
                    FtCheck(p + "-a", "进第一间，搜箱子", TillRoom, () => { FtEnter(_ftA); FtOpenBox(new[] { "nuts_metal", "red_beer" }); });
                    FtWait(p + "-boxwait", TillBox);
                    FtCheck(p + "-box", "把倒下不丢的左轮放进箱子，窗口开着", TillRoom, () =>
                    {
                        FtNeed(LootWindow.IsOpen, "箱子窗口没开着");
                        if (LootWindow.IsOpen) FtInto("背包里-倒下不丢的左轮", LootWindow.DevGrid);
                    });
                    break;
                case "kit-bag":
                case "kit-ground":
                case "kit-other":
                    FtCheck(p + "-a", "进第一间，摆手术工具", TillRoom, () =>
                    {
                        FtEnter(_ftA);
                        if (RunSession.Current == null) return;
                        FtOwn("手术工具", "surgery_tool", Ft("背包-自己的大背包"));
                        if (t.Plot != "kit-bag") FtGround("手术工具");
                        FtDone();
                    });
                    if (t.Plot == "kit-other")
                    {
                        FtCheck(p + "-a2", "离开第一间", TillRoute, () => { FtLeaveRoom(); RunSession.DevCloseCapture(); });
                        FtCheck(p + "-b", "进第二间", TillRoom, () => { FtEnter(_ftB); FtDone(); });
                    }
                    FtCheck(p + "-out", "离开这间", TillRoute, () => { FtLeaveRoom(); RunSession.DevCloseCapture(); });
                    break;
                case "pass":
                    FtCheck(p + "-slots", "路线图上：门禁卡往辅助格、装备格各放一张，放得进就留着", 0.2f, () =>
                    {
                        foreach (var s in new[] { new { K = "辅助格-门禁卡", Slot = GearWindow.FirstUtilitySlot }, new { K = "护甲格-门禁卡", Slot = GearWindow.FirstArmorSlot } })
                        {
                            FtOwn(s.K, KeyCards.PassId, null);
                            FtGround(s.K);
                            string why;
                            bool took = Ft(s.K) != null && GearWindow.DevPut(s.Slot, Ft(s.K), out why);
                            RunSession.EtLine("门禁卡|" + s.K + "|" + (took ? "收" : "不收"));
                            if (!took && Ft(s.K) != null) { Ft(s.K).Destroy(); _ft.Remove(s.K); }
                        }
                        FtOwn("背包里-门禁卡", KeyCards.PassId, Ft("背包-自己的大背包"));
                        FtOwn("额外口袋-门禁卡", KeyCards.PassId, _ftExtra);
                    });
                    FtCheck(p + "-a", "进第一间：门禁卡放进销毁格，另一张被夺走，放倒全部离开，缴获窗口开着", TillRoute, () =>
                    {
                        FtEnter(_ftA);
                        List<Unit> foes = FtFoes(1);
                        if (foes == null) return;
                        string why;
                        FtOwn("销毁格-门禁卡", KeyCards.PassId, null);
                        if (Ft("销毁格-门禁卡") == null || !TrashWindow.DevPut(Ft("销毁格-门禁卡"), out why)) _ftBad.Add("门禁卡放不进销毁格");
                        FtOwn("缴获-门禁卡", KeyCards.PassId, Ft("背包-自己的大背包"));
                        if (Ft("缴获-门禁卡") != null) { RunSession.DevFateTakeAway(Ft("缴获-门禁卡"), foes[0].Id); foes[0].Grabbed = new HeldItem { IsLight = true }; }
                        FtDone();
                        DevCmds.DownAll(false);
                        FtLeaveRoom();
                    });
                    FtWait(p + "-capwait", TillCapture);
                    FtCheck(p + "-cap", "缴获窗口里有门禁卡，留着不拿", TillRoute, () =>
                    {
                        FtNameCapture("缴获");
                        FtNeed(CaptureWindow.DevItems().Contains(Ft("缴获-门禁卡")), "门禁卡没进缴获窗口");
                    });
                    break;
                case "direct":
                    FtCheck(p + "-a", "进第一间：一件被夺走不夺回，箱子里放一件自己的，换来一件放不下的，背包里一张门禁卡", TillRoom, () =>
                    {
                        FtEnter(_ftA);
                        List<Unit> foes = FtFoes(1);
                        if (foes == null) return;
                        FtDisarm(foes[0], 1, "手-右-自己的匕首");
                        FtOwn("背包里-门禁卡", KeyCards.PassId, Ft("背包-自己的大背包"));
                        if (FtOwn("换来的", "red_beer", null) != null) { RunSession.DevLootAdd(Ft("换来的")); RunSession.DevFateBarter(Ft("换来的")); }
                        FtOpenBox(new[] { "nuts_metal", "red_beer" });
                    });
                    FtWait(p + "-boxwait", TillBox);
                    FtCheck(p + "-box", "螺丝刀放进箱子，关上，离开", TillRoute, () =>
                    {
                        FtNeed(LootWindow.IsOpen, "箱子窗口没开着");
                        if (LootWindow.IsOpen) { FtInto("背包里-自己的螺丝刀", LootWindow.DevGrid); LootWindow.Close(); }
                        FtDone();
                        FtLeaveRoom();
                        RunSession.DevCloseCapture();
                    });
                    break;
            }
        }









        private static readonly string[] EsAlso = { "a-direct", "b-down-ins", "x-cap-abandon", "m-route" };






        private static readonly string[][] EsNotOwn =
        {
            new[] { "只加不减的编号，认过期的登记用", "GameBridge._hookGen", "ReturnLedger._token" },
            new[] { "别的组睡觉、用药时写的一句话，这四趟不碰", "SleepWatch.Last", "Drugs.LastAddictionText" },
            new[] { "放弃时关缴获窗口先清零、紧接着就读，读完没用；不走放弃的一趟留着前面那趟的", "RoomCapture.DroppedFound" },
        };






        private static bool EsOwn(string when, string row)
        {
            if (when != "结算后" && when != "回店后" && when != "丢下后") return false;
            string name = row.Substring(0, row.IndexOf('='));
            if (name.Substring(name.IndexOf('.') + 1).StartsWith("Dev")) return false;
            return !EsNotOwn.Concat(RunSession.TripFields.Kept()).Any(k => System.Array.IndexOf(k, name, 1) > 0);
        }


        private static bool EsKeepCrate(FtTrip t) { return t.Id == "e-crate-a"; }


        private static void EsCrate(string when)
        {
            if (_ftTrip == null || !_ftTrip.Id.StartsWith("e-crate")) return;
            PixelWindow w = OverflowCrate.DevWindow;
            string look;
            try { look = w == null ? "没有" : w.rectTransform != null && w.rectTransform.gameObject.activeInHierarchy ? "在" : "没了"; }
            catch (System.Exception ex) { look = "问出错 " + ex.GetType().Name; }
            RunSession.EtLine("储藏区|" + when + "|" + (OverflowCrate.IsOpen ? "记着开着" : "记着没开") + "|画面" + look + "|里面 " + OverflowCrate.Items().Count + " 件");
        }


        private static void EsDump(string when)
        {
            EsCrate(when);
            if (when == "回店后" || when == "丢下后")
            {

                if (HomeReturn.DevRefuse.Count > 0 || HomeReturn.DevThrowAt != null || (_ftTrip != null && _ftTrip.ThrowAt != null)) ProbeLog.Line("[收尾开关] 故意|关");
                HomeReturn.DevRefuse.Clear();
                if (HomeReturn.DevThrowAt != null) RunSession.EtLine("试|没抛|" + HomeReturn.DevThrowAt);
                HomeReturn.DevThrowAt = null;
                EsDroppedItem = null;
                if (_esRemainsKey >= 0)
                {
                    RunSession.EtLine("遗骸记录|" + RmKey());
                    RmSetKey(_esRemainsKey);
                    _esRemainsKey = -1;
                    RunSession.DevRemains = false;
                }
                foreach (string k in new[] { _ftTrip == null ? "-" : EsBlade(_ftTrip), "店里-磨过的刀" })
                    if (_ftTrip != null && _ftTrip.Id.StartsWith("e-honed") && Ft(k) != null && !FtDead(Ft(k)))
                        RunSession.EtLine("磨刃|" + k + "|" + (OreUse.IsHoned(Ft(k)) ? "还磨着" : "钝了"));
            }
            if (_ftTrip == null || !_ftTrip.Id.StartsWith("e-") && System.Array.IndexOf(EsAlso, _ftTrip.Id) < 0) return;
            List<string> rows;
            try { rows = RunSession.DevTripDump(); }
            catch (System.Exception e) { RunSession.EtLine("清|" + when + "|读不了|" + e.GetType().Name); return; }
            bool all = _ftTrip.Id.StartsWith("e-");
            foreach (string r in rows) if (all || EsOwn(when, r)) RunSession.EtLine("清|" + when + "|" + r);

            if (when == "丢下后") RunSession.EtLine("清|丢下后|HomeReturn._pending=" + (HomeReturn.DevPendingCount == 0 ? "空" : "非空"));
        }
    }
}
#endif
