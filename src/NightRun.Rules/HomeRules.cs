using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum HomeWay { Normal, Late, NotDeparted, Direct }


    public struct HomeFacts
    {
        public bool InStore, HasRoute, Settled;
        public HomeFacts(bool inStore, bool hasRoute, bool settled) { InStore = inStore; HasRoute = hasRoute; Settled = settled; }
    }




    public enum HomeStep
    {

        BackCloseSummary, BackTrash, BackStrays, BackMachines, BackForgetMachines, BackAsk, BackNoAsk, BackForce,

        MusicEnd, Ledger, OpenGate, CloseSummary, PurgeDead, TrashBack, BagOpen, ShelfClose, ShelfFinish, LookClose, DevProbe, DevStop, CloseCapture, Refund,
        BattleClose, BoardClose, RouteClose,
        DirectTaken, DirectKept, DirectBarter, DirectPasses,
        OreLook, ReturnCarried, Pockets, GearClose, TrashClose, Strays, Machines, Fallen, DropGrounds, ResetGround, HomeEnd, DietBack,

        SummaryClose, ClearBattle, ClearActive, NotifyLeft, OreEnd, OreKeep, ForgetHooked, BagEnd, Flush,

        DropAlways, TransitCancel, DietForget, MenluClose, ChallengeClose, BagButton,
        LogStale, StaleActive, NotifyStale, OreForget, ForgetHookedBare, GearForget, TrashForget, LootForget, CaptureForget, ShelfForget, HomeClear, ShelfRegistered,
        RouteCloseBare, SummaryCloseBare, LearnClose, DropFields,
    }

    public sealed class HomeRule
    {
        public readonly string Name;
        public readonly IReadOnlyList<Step<HomeStep>> Steps;

        public readonly IReadOnlyList<Step<HomeStep>> Tail;
        public HomeRule(string name, IReadOnlyList<Step<HomeStep>> steps, IReadOnlyList<Step<HomeStep>> tail) { Name = name; Steps = steps; Tail = tail; }

#if !NR_RELEASE
        public HomeRule DevWith(IReadOnlyList<Step<HomeStep>> steps, IReadOnlyList<Step<HomeStep>> tail) { return new HomeRule(Name, steps, tail); }
#endif
    }


    public static class HomeRules
    {

        private static Step<HomeStep> S(HomeStep s, string guard) { return new Step<HomeStep>(s, guard); }

        private static IReadOnlyList<Step<HomeStep>> List(params Step<HomeStep>[][] parts)
        {
            var l = new List<Step<HomeStep>>();
            foreach (Step<HomeStep>[] p in parts) l.AddRange(p);
            return l.AsReadOnly();
        }

        private static readonly IReadOnlyList<Step<HomeStep>> Nothing = new Step<HomeStep>[0];



        private static readonly Step<HomeStep>[] BackFirst = { S(HomeStep.BackTrash, "销毁格子放回"), S(HomeStep.BackStrays, "送回没带走的预设物品") };


        public static readonly HomeRule BackOut = new HomeRule("撤出来", List(BackFirst, new[] { S(HomeStep.BackMachines, "送回奇物机器"), S(HomeStep.BackAsk, "返回店铺") }), Nothing);


        public static readonly HomeRule BackDown = new HomeRule("倒下",
            List(new[] { S(HomeStep.BackCloseSummary, "关结算窗口") }, BackFirst, new[] { S(HomeStep.BackForgetMachines, "送回奇物机器"), S(HomeStep.BackNoAsk, "返回店铺") }), Nothing);




        public static readonly HomeRule StuckOut = new HomeRule("撤出来，窗口开不出来", List(BackFirst, new[] { S(HomeStep.BackMachines, "送回奇物机器"), S(HomeStep.BackForce, "直接返回店铺") }), Nothing);
        public static readonly HomeRule StuckDown = new HomeRule("倒下，窗口开不出来", List(BackFirst, new[] { S(HomeStep.BackForgetMachines, "送回奇物机器"), S(HomeStep.BackForce, "直接返回店铺") }), Nothing);

        public static HomeRule Back(bool down, bool stuck) { return stuck ? down ? StuckDown : StuckOut : down ? BackDown : BackOut; }



        private static readonly Step<HomeStep>[] Open =
        {
            S(HomeStep.MusicEnd, "停夜行配乐"), S(HomeStep.Ledger, "回店：去向账记下身上地上的东西"), S(HomeStep.OpenGate, "回店：接手原版销毁"),
            S(HomeStep.CloseSummary, "关结算窗口"),
            S(HomeStep.PurgeDead, "回店：拿掉坏掉的物品"), S(HomeStep.TrashBack, "销毁格子放回"),
        };


        private static readonly Step<HomeStep>[] Bag = { S(HomeStep.BagOpen, "背包：离开前打开") };





        private static readonly Step<HomeStep>[] Shut =
        {
            S(HomeStep.ShelfClose, "收起店里的库存窗口"), S(HomeStep.ShelfFinish, "库存来的登记收尾"), S(HomeStep.LookClose, "收起外观窗口"),
            S(HomeStep.DevProbe, "开发探针收尾"), S(HomeStep.DevStop, "停巡检"), S(HomeStep.CloseCapture, "收缴获窗口"), S(HomeStep.Refund, "退还弹匣里的子弹"),
            S(HomeStep.BattleClose, "关战斗画面"), S(HomeStep.BoardClose, "关目标板"), S(HomeStep.RouteClose, "关路线图"),
        };





        private static readonly Step<HomeStep>[] Unsettled =
        {
            S(HomeStep.DirectTaken, "没结算：夺走的结账"), S(HomeStep.DirectKept, "没结算：销毁箱子里留着的"), S(HomeStep.DirectBarter, "没结算：销毁换来放不下的"), S(HomeStep.DirectPasses, "没结算：收走门禁卡"),
        };

        private static readonly Step<HomeStep>[] Carry =
        {
            S(HomeStep.OreLook, "记下身上磨过的刀"),
            S(HomeStep.ReturnCarried, "库存来的放回原处"), S(HomeStep.Pockets, "先搬背包和口袋"), S(HomeStep.GearClose, "关装备窗口"), S(HomeStep.TrashClose, "关销毁窗口"),
            S(HomeStep.Strays, "送回没带走的预设物品"), S(HomeStep.Machines, "送回奇物机器"), S(HomeStep.Fallen, "回店：捡回落在地上的"),
            S(HomeStep.DropGrounds, "各房间地面上的"), S(HomeStep.ResetGround, "地面按房间存的清掉"), S(HomeStep.HomeEnd, "回店：忘掉记的原处"), S(HomeStep.DietBack, "饮食需求：还剩下的"),
        };

        private static readonly Step<HomeStep>[] TailHead = { S(HomeStep.SummaryClose, "回店：结算窗口还开着就关"), S(HomeStep.ClearBattle, "清对局"), S(HomeStep.ClearActive, "清夜行记号"), S(HomeStep.NotifyLeft, "告诉别的模组离开了") };
        private static readonly Step<HomeStep>[] Ore = { S(HomeStep.OreEnd, "磨过的刀回店摘标签") };
        private static readonly Step<HomeStep>[] OreKeep = { S(HomeStep.OreKeep, "磨过的刀回店摘标签") };
        private static readonly Step<HomeStep>[] TailEnd = { S(HomeStep.ForgetHooked, "不再认这一趟接过的物品"), S(HomeStep.BagEnd, "背包：清夜行记号"), S(HomeStep.Flush, "日志落盘") };

        private static readonly IReadOnlyList<Step<HomeStep>> Full = List(Open, Bag, Shut, Carry), Tail = List(TailHead, Ore, TailEnd);

        public static readonly HomeRule Normal = new HomeRule("正常回店", Full, Tail);
        public static readonly HomeRule Late = new HomeRule("人在店里补做", List(Open, Shut, Carry), Tail);

        public static readonly HomeRule NotDeparted = new HomeRule("没出发", Full, List(TailHead, OreKeep, TailEnd));
        public static readonly HomeRule Direct = new HomeRule("没结算直接回店", List(Open, Bag, Shut, Unsettled, Carry), Tail);





        public static HomeWay WayOf(HomeFacts f) { return f.InStore ? HomeWay.Late : !f.HasRoute ? HomeWay.NotDeparted : f.Settled ? HomeWay.Normal : HomeWay.Direct; }

        public static HomeRule Of(HomeFacts f)
        {
            switch (WayOf(f))
            {
                case HomeWay.Late: return Late;
                case HomeWay.NotDeparted: return NotDeparted;
                case HomeWay.Normal: return Normal;
                default: return Direct;
            }
        }



        private static readonly Step<HomeStep>[] Always =
        {
            S(HomeStep.DropAlways, "清每次都要清的账"), S(HomeStep.TransitCancel, "交通配额：撤销退还"), S(HomeStep.DietForget, "饮食需求：丢下这一趟"), S(HomeStep.BagEnd, "背包：丢下夜行记号"),
            S(HomeStep.LookClose, "收起外观窗口"), S(HomeStep.MenluClose, "收起排班窗口"), S(HomeStep.ChallengeClose, "收起挑战窗口"), S(HomeStep.BagButton, "拆关闭背包按钮"),
        };


        private static readonly Step<HomeStep>[] Stale =
        {
            S(HomeStep.LogStale, "写丢下了什么"), S(HomeStep.StaleActive, "清夜行记号"), S(HomeStep.NotifyStale, "告诉别的模组离开了"),
            S(HomeStep.OreForget, "忘掉磨过的刀"), S(HomeStep.ForgetHookedBare, "不再认这一趟接过的物品"),
            S(HomeStep.GearForget, "忘掉装备窗口"), S(HomeStep.TrashForget, "忘掉销毁窗口"), S(HomeStep.LootForget, "忘掉箱子窗口"), S(HomeStep.CaptureForget, "忘掉缴获窗口"),
            S(HomeStep.ShelfForget, "忘掉库存窗口"), S(HomeStep.HomeClear, "忘掉回店要放回的原处"), S(HomeStep.ShelfRegistered, "忘掉库存来的登记"),
            S(HomeStep.BattleClose, "关战斗画面"), S(HomeStep.BoardClose, "关目标板"), S(HomeStep.RouteCloseBare, "关路线图"), S(HomeStep.SummaryCloseBare, "关结算窗口"),
            S(HomeStep.LearnClose, "关情境卡"), S(HomeStep.DevProbe, "开发探针收尾"), S(HomeStep.DropFields, "清这一趟的账"), S(HomeStep.Flush, "日志落盘"),
        };


        public static readonly HomeRule DropClean = new HomeRule("没有没收尾的", List(Always), Nothing);
        public static readonly HomeRule DropStale = new HomeRule("有没收尾的", List(Always, Stale), Nothing);

        public static HomeRule Drop(bool stale) { return stale ? DropStale : DropClean; }




        public static void Run(HomeRule rule, Func<HomeStep, bool> doIt, Action<string, Action> tryIt, Action<HomeStep> done)
        {
            try { StepRun.Go(rule.Steps, doIt, tryIt, done); }
            finally { StepRun.Go(rule.Tail, doIt, tryIt, done); }
        }

#if !NR_RELEASE
        public static readonly IReadOnlyList<HomeRule> All = new[] { BackOut, BackDown, StuckOut, StuckDown, Normal, Late, NotDeparted, Direct, DropClean, DropStale };


        public static string Name(HomeStep s)
        {
            switch (s)
            {
                case HomeStep.BackAsk: case HomeStep.BackNoAsk: case HomeStep.BackForce: case HomeStep.MusicEnd: case HomeStep.DevStop: case HomeStep.Flush:
                case HomeStep.DropAlways: case HomeStep.ShelfRegistered: return null;
                case HomeStep.BackForgetMachines: return "BackMachines";
                case HomeStep.OreKeep: return "OreEnd";
                case HomeStep.StaleActive: return "ClearActive";
                case HomeStep.NotifyStale: return "NotifyLeft";
                case HomeStep.ForgetHookedBare: return "ForgetHooked";
                case HomeStep.RouteCloseBare: return "RouteClose";
                case HomeStep.SummaryCloseBare: return "SummaryClose";
                case HomeStep.DropFields: return "Fields";
                default: return s.ToString();
            }
        }
#endif
    }
}
