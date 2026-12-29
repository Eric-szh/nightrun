using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum EndWay { Out, NoRoom, Abandon, Shed, DownInsured, DownBare }


    public enum EndCause { Left, NoRoomYet, GaveUp, ShedBag, Down }

    public struct EndFacts
    {
        public EndCause Cause;
        public bool Insured;
        public EndFacts(EndCause cause, bool insured) { Cause = cause; Insured = insured; }
    }


    public enum LossCount { Nothing, Abandoned, OutOnly, Everything }





    public enum EndStep
    {
        Music,
        CloseCaptureDrop, AbandonCount, AbandonTrash, AbandonRescue, AbandonLoot,
        ExitGoods, SettleTaken, TrashBack, CloseCapture,
        DropFixed, LoseCash,
        BoxKeepsakes,
        CountBefore, DropKept, DropBarter, CountDropped, GatePasses,
        EndActive, Shortcut, Consume, DietBack, CountFound,
        LeftBehind,
        Shed, Luck, CareAll, CareOwn, CareNone, Cut, DayPerks, Kit,
        DownRescue, GroundKeepsakes, Keepsakes, DownLoot, LoseGear,
        Wounds, Rep, Perfect, Menlu, Bounty, DumpRecord, Summary,
    }


    public sealed class EndRule
    {
        public readonly EndWay Way;
        public readonly bool Down, Insured;

        public readonly string Title, Why, BackWhy;

        public readonly bool GaveUp;
        public readonly LossCount Loss;

        public readonly bool Ask;
        public readonly IReadOnlyList<Step<EndStep>> Steps;

        public EndRule(EndWay way, bool down, bool insured, string title, string why, string backWhy, bool gaveUp, LossCount loss, bool ask, IReadOnlyList<Step<EndStep>> steps)
        {
            Way = way; Down = down; Insured = insured; Title = title; Why = why; BackWhy = backWhy; GaveUp = gaveUp; Loss = loss; Ask = ask; Steps = steps;
        }

#if !NR_RELEASE

        public EndRule DevWith(IReadOnlyList<Step<EndStep>> steps) { return new EndRule(Way, Down, Insured, Title, Why, BackWhy, GaveUp, Loss, Ask, steps); }
#endif
    }





    public static class EndRules
    {

        private static Step<EndStep> S(EndStep s, string guard) { return new Step<EndStep>(s, guard); }

        private static IReadOnlyList<Step<EndStep>> List(params Step<EndStep>[][] parts)
        {
            var l = new List<Step<EndStep>>();
            foreach (Step<EndStep>[] p in parts) l.AddRange(p);
            return l.AsReadOnly();
        }

        private static readonly Step<EndStep>[] Head = { S(EndStep.Music, "收尾配乐") };


        private static readonly Step<EndStep>[] GiveUp =
        {
            S(EndStep.CloseCaptureDrop, "放弃：关缴获窗口、没拿的丢掉"), S(EndStep.AbandonCount, "放弃：数丢了几件"), S(EndStep.AbandonTrash, "放弃：销毁格子先放回"),
            S(EndStep.AbandonRescue, "放弃：战利品里自己的东西挪出来"), S(EndStep.AbandonLoot, "放弃：丢掉战利品"),
        };

        private static readonly Step<EndStep>[] ExitGoods = { S(EndStep.ExitGoods, "撤离点给货") };
        private static readonly Step<EndStep>[] Taken = { S(EndStep.SettleTaken, "夺械：没夺回来的销毁") };
        private static readonly Step<EndStep>[] TrashBack = { S(EndStep.TrashBack, "销毁格子放回") };
        private static readonly Step<EndStep>[] CloseCapture = { S(EndStep.CloseCapture, "关缴获窗口") };

        private static readonly Step<EndStep>[] Middle =
        {
            S(EndStep.CountBefore, "数搜到几件"), S(EndStep.DropKept, "销毁箱子里留着的物品"), S(EndStep.DropBarter, "销毁换来放不下的"), S(EndStep.CountDropped, "数丢了几件"),

            S(EndStep.GatePasses, "收走门禁卡"),
            S(EndStep.EndActive, "这一趟不再进行"), S(EndStep.Shortcut, "记检修通道"),
            S(EndStep.Consume, "扣消耗品"), S(EndStep.DietBack, "饮食需求：还剩下的"), S(EndStep.CountFound, "数带得回几件"),
        };


        private static readonly Step<EndStep>[] Left = { S(EndStep.LeftBehind, "留在别的房间的丢掉") };
        private static readonly Step<EndStep>[] Shed = { S(EndStep.Shed, "金蝉脱壳：丢下背包里的东西") };
        private static readonly Step<EndStep>[] Luck = { S(EndStep.Luck, "记手气") };
        private static readonly Step<EndStep>[] CareAll = { S(EndStep.CareAll, "记保养度") };
        private static readonly Step<EndStep>[] CareOwn = { S(EndStep.CareOwn, "记保养度") };
        private static readonly Step<EndStep>[] CareNone = { S(EndStep.CareNone, "记保养度") };
        private static readonly Step<EndStep>[] Cut = { S(EndStep.Cut, "有人抽成") };
        private static readonly Step<EndStep>[] Perks = { S(EndStep.DayPerks, "手痒、心软"), S(EndStep.Kit, "看手术工具") };


        private static readonly Step<EndStep>[] DropFixed = { S(EndStep.DropFixed, "丢掉房里搬不走的"), S(EndStep.LoseCash, "丢掉偷来的钱") };
        private static readonly Step<EndStep>[] BoxKeepsakes = { S(EndStep.BoxKeepsakes, "倒下不丢的从箱子里送回店") };
        private static readonly Step<EndStep>[] LoseInsured = { S(EndStep.GroundKeepsakes, "地上倒下不丢的送回店"), S(EndStep.DownRescue, "战利品里自己的东西挪出来"), S(EndStep.DownLoot, "丢掉战利品") };
        private static readonly Step<EndStep>[] LoseBare = { S(EndStep.Keepsakes, "倒下不丢的送回店"), S(EndStep.DownLoot, "丢掉战利品"), S(EndStep.LoseGear, "丢掉自己的装备") };

        private static readonly Step<EndStep>[] Score = { S(EndStep.Wounds, "记伤势"), S(EndStep.Rep, "结算声望"), S(EndStep.Perfect, "完美潜行") };
        private static readonly Step<EndStep>[] Menlu = { S(EndStep.Menlu, "完美潜行：给门路") };
        private static readonly Step<EndStep>[] Last = { S(EndStep.Bounty, "治安部赏金"), S(EndStep.DumpRecord, "写战斗记录"), S(EndStep.Summary, "开结算窗口") };

        private static readonly IReadOnlyList<Step<EndStep>> OutSteps =
            List(Head, ExitGoods, Taken, TrashBack, CloseCapture, Middle, Left, Luck, CareAll, Cut, Perks, Score, Menlu, Last);

        private const string OutTitle = "撤出来了", OutBack = "撤出来", DownWhy = "你倒下了", DownBack = "倒下", GiveUpTitle = "放弃并返回";


        public static readonly EndRule Out = new EndRule(EndWay.Out, false, false, OutTitle, OutTitle, OutBack, false, LossCount.Nothing, false, OutSteps);


        public static readonly EndRule NoRoom = new EndRule(EndWay.NoRoom, false, false, OutTitle, OutTitle, OutBack, false, LossCount.Nothing, false, OutSteps);

        public static readonly EndRule Abandon = new EndRule(EndWay.Abandon, false, false, GiveUpTitle, GiveUpTitle, OutBack, true, LossCount.Abandoned, false,
            List(Head, DropFixed, GiveUp, Taken, TrashBack, Middle, Luck, CareAll, Perks, Score, Last));

        public static readonly EndRule ShedBag = new EndRule(EndWay.Shed, false, false, OutTitle, OutTitle, OutBack, false, LossCount.Nothing, false,
            List(Head, ExitGoods, Taken, TrashBack, CloseCapture, Middle, Left, Shed, Luck, CareAll, Cut, Perks, Score, Menlu, Last));

        public static readonly EndRule DownInsured = new EndRule(EndWay.DownInsured, true, true, "倒下（有保险）", DownWhy, DownBack, false, LossCount.OutOnly, true,
            List(Head, DropFixed, Taken, TrashBack, CloseCapture, BoxKeepsakes, Middle, Luck, CareOwn, Perks, LoseInsured, Score, Last));

        public static readonly EndRule DownBare = new EndRule(EndWay.DownBare, true, false, "倒下（没保险）", DownWhy, DownBack, false, LossCount.Everything, true,
            List(Head, DropFixed, Taken, TrashBack, CloseCapture, BoxKeepsakes, Middle, Luck, CareNone, Perks, LoseBare, Score, Last));


        public static EndWay WayOf(EndFacts f)
        {
            switch (f.Cause)
            {
                case EndCause.Left: return EndWay.Out;
                case EndCause.NoRoomYet: return EndWay.NoRoom;
                case EndCause.GaveUp: return EndWay.Abandon;
                case EndCause.ShedBag: return EndWay.Shed;
                case EndCause.Down: return f.Insured ? EndWay.DownInsured : EndWay.DownBare;
                default: throw new ArgumentOutOfRangeException("f", f.Cause, "没写怎么结束");
            }
        }

        public static EndRule Of(EndFacts f)
        {
            switch (WayOf(f))
            {
                case EndWay.Out: return Out;
                case EndWay.NoRoom: return NoRoom;
                case EndWay.Abandon: return Abandon;
                case EndWay.Shed: return ShedBag;
                case EndWay.DownInsured: return DownInsured;
                default: return DownBare;
            }
        }

#if !NR_RELEASE
        public static readonly IReadOnlyList<EndRule> All = new[] { Out, NoRoom, Abandon, ShedBag, DownInsured, DownBare };


        public static string Name(EndStep s)
        {
            switch (s)
            {
                case EndStep.CloseCaptureDrop: return "CloseCapture";
                case EndStep.AbandonCount: case EndStep.CountBefore: case EndStep.CountDropped: case EndStep.CountFound: case EndStep.DropFixed: case EndStep.LoseCash: return null;
                default: return s.ToString();
            }
        }
#endif
    }
}
