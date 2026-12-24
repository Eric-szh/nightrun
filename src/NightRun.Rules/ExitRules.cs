using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public struct ExitFacts
    {
        public RoomSort Sort;
        public bool Shed, Down, AtExit;
        public ExitFacts(RoomSort sort, bool shed, bool down, bool atExit) { Sort = sort; Shed = shed; Down = down; AtExit = atExit; }
    }


    public enum LegEnd { None, A, B }






    public enum ExitStep
    {

        CloseLoot, Stats, Carry, Luck, Headscarf, Hands, DataOut, Cells, Armor, Utility, Remember,
        Alarm, AmbushFacts, Returners,
        RoomEnd, Rep, Seen, Music, FightOver, CloseView,

        ShedSay, ShedSayCorridor,
        MarkDone, RoomDone, NoteRoom, BossCleared,
        Leave, LeaveCorridor, LeaveShed,
        Route, DevRegress, Capture,
        FinishDown, FinishShed,
        AmbushNote, GatePassed, LandA, LandB, NoteCorridor, NoteGate, ThenLeave,
        Flush,
    }


    public sealed class ExitRule
    {
        public readonly string Name;
        public readonly IReadOnlyList<Step<ExitStep>> Steps;

        public readonly string End;

        public readonly LegEnd ChaseStay;

        public readonly bool NoteNow;

        public ExitRule(string name, IReadOnlyList<Step<ExitStep>> steps, string end, LegEnd chaseStay, bool noteNow)
        {
            Name = name; Steps = steps; End = end; ChaseStay = chaseStay; NoteNow = noteNow;
        }


        public ExitRule With(IReadOnlyList<Step<ExitStep>> steps = null, string end = "\u0000", LegEnd? chaseStay = null, bool? noteNow = null)
        {
            return new ExitRule(Name, steps ?? Steps, end == "\u0000" ? End : end, chaseStay ?? ChaseStay, noteNow ?? NoteNow);
        }
    }






    public static class ExitRules
    {
        private static Step<ExitStep> S(ExitStep s, string guard = null) { return new Step<ExitStep>(s, guard); }


        private static readonly Step<ExitStep>[] Head =
        {
            S(ExitStep.CloseLoot, "收起箱子窗口"), S(ExitStep.Stats), S(ExitStep.Carry), S(ExitStep.Luck),
            S(ExitStep.Headscarf, "头巾：目击者磨耐久"), S(ExitStep.Hands), S(ExitStep.DataOut),
            S(ExitStep.Cells, "写回电池电量"), S(ExitStep.Armor, "写回护甲耐久"), S(ExitStep.Utility, "读辅助格"),
            S(ExitStep.Remember, "记住房间"),
        };


        private static readonly Step<ExitStep>[] RoomOnly =
        {
            S(ExitStep.Alarm, "记警报"), S(ExitStep.AmbushFacts, "记截击要看的几项"), S(ExitStep.Returners, "记回来的扒手"),
        };

        private static readonly Step<ExitStep>[] Tail =
        {
            S(ExitStep.RoomEnd), S(ExitStep.Rep), S(ExitStep.Seen), S(ExitStep.Music), S(ExitStep.FightOver), S(ExitStep.CloseView),
        };

        private static IReadOnlyList<Step<ExitStep>> Room(params Step<ExitStep>[] rest)
        {
            var l = new List<Step<ExitStep>>(Head);
            l.AddRange(RoomOnly);
            l.AddRange(Tail);
            l.AddRange(rest);
            return l.AsReadOnly();
        }

        private static IReadOnlyList<Step<ExitStep>> Corr(params Step<ExitStep>[] rest)
        {
            var l = new List<Step<ExitStep>>(Head);
            l.AddRange(Tail);
            l.AddRange(rest);
            return l.AsReadOnly();
        }

        private static readonly Step<ExitStep> Boss = S(ExitStep.BossCleared, "记难关房打通过");

        private static readonly Step<ExitStep> BossCorr = S(ExitStep.BossCleared);
        private static readonly Step<ExitStep> Capture = S(ExitStep.Capture, "缴获窗口");
        private static readonly Step<ExitStep> Ambush = S(ExitStep.AmbushNote);

        public static readonly ExitRule RoomOut = new ExitRule("普通房，走出去", Room(
            S(ExitStep.MarkDone), S(ExitStep.RoomDone), S(ExitStep.NoteRoom), Boss, S(ExitStep.Leave), S(ExitStep.Route),
            S(ExitStep.DevRegress, "开发：回归房留下枪"), Capture, S(ExitStep.Flush)), null, LegEnd.None, true);

        public static readonly ExitRule RoomDown = new ExitRule("普通房，倒下", Room(
            S(ExitStep.FinishDown)), null, LegEnd.None, true);

        public static readonly ExitRule RoomShed = new ExitRule("普通房，脱壳", Room(
            S(ExitStep.ShedSay), S(ExitStep.MarkDone), Boss, S(ExitStep.FinishShed)), null, LegEnd.None, true);

        public static readonly ExitRule CorrPassed = new ExitRule("过道，走到头", Corr(
            BossCorr, S(ExitStep.LeaveCorridor), Ambush, S(ExitStep.LandB), S(ExitStep.NoteCorridor), S(ExitStep.Route), Capture, S(ExitStep.Flush)),
            "passed", LegEnd.A, false);

        public static readonly ExitRule CorrBack = new ExitRule("过道，退回", Corr(
            BossCorr, S(ExitStep.LeaveCorridor), Ambush, S(ExitStep.LandA), S(ExitStep.NoteCorridor), S(ExitStep.Route), Capture, S(ExitStep.Flush)),
            "back", LegEnd.B, false);

        public static readonly ExitRule CorrDown = new ExitRule("过道，倒下", Corr(
            BossCorr, S(ExitStep.LeaveCorridor), Ambush, S(ExitStep.FinishDown)), "downed", LegEnd.B, false);

        public static readonly ExitRule CorrShedAtExit = new ExitRule("过道，站在出口格上脱壳", Corr(
            BossCorr, S(ExitStep.ShedSayCorridor), S(ExitStep.LeaveShed), S(ExitStep.FinishShed)), null, LegEnd.A, false);

        public static readonly ExitRule CorrShed = new ExitRule("过道，别处脱壳", Corr(
            BossCorr, S(ExitStep.ShedSayCorridor), S(ExitStep.LeaveShed), S(ExitStep.FinishShed)), null, LegEnd.B, false);

        public static readonly ExitRule GatePassed = new ExitRule("闸门过道，走出去", Corr(
            BossCorr, S(ExitStep.LeaveCorridor), Ambush, S(ExitStep.GatePassed), S(ExitStep.LandA), S(ExitStep.NoteGate), Capture, S(ExitStep.ThenLeave), S(ExitStep.Flush)),
            "passed", LegEnd.A, false);


        public static readonly IReadOnlyList<ExitRule> All = new[] { RoomOut, RoomDown, RoomShed, CorrPassed, CorrBack, CorrDown, CorrShedAtExit, CorrShed, GatePassed };


        public static ExitRule Of(ExitFacts f)
        {
            if (f.Sort == RoomSort.Rest || f.Sort == RoomSort.Stop) throw new ArgumentException("休整房、不打仗的一站没有对局，走不到收尾", "f");
            bool corridor = f.Sort == RoomSort.Corridor || f.Sort == RoomSort.GateCorridor;
            if (f.Shed) return !corridor ? RoomShed : f.AtExit ? CorrShedAtExit : CorrShed;
            if (corridor)
            {
                if (f.Down) return CorrDown;
                if (f.AtExit) return f.Sort == RoomSort.GateCorridor ? GatePassed : CorrPassed;
                return CorrBack;
            }
            return f.Down ? RoomDown : RoomOut;
        }

#if !NR_RELEASE

        public static string Name(ExitStep s)
        {
            switch (s)
            {
                case ExitStep.CloseLoot: return "收箱子窗口";
                case ExitStep.Stats: return "写统计";
                case ExitStep.Carry: return "随身状态写回";
                case ExitStep.Luck: return "好运管完没有";
                case ExitStep.Headscarf: return "头巾磨耐久";
                case ExitStep.Hands: return "手上两把枪写回";
                case ExitStep.DataOut: return "数据记录出门";
                case ExitStep.Cells: return "电池写回";
                case ExitStep.Armor: return "护甲写回";
                case ExitStep.Utility: return "读辅助格";
                case ExitStep.Remember: return "记住房间";
                case ExitStep.Alarm: return "警报";
                case ExitStep.AmbushFacts: return "截击要看的几项";
                case ExitStep.Returners: return "回来的扒手";
                case ExitStep.Rep: return "声望记账";
                case ExitStep.Seen: return "被看见被发现";
                case ExitStep.Music: return "配乐收尾";
                case ExitStep.FightOver: return "收掉对局";
                case ExitStep.CloseView: return "关战斗画面";
                case ExitStep.ShedSay: case ExitStep.ShedSayCorridor: case ExitStep.Flush: return null;
                case ExitStep.RoomEnd: case ExitStep.RoomDone: return null;
                case ExitStep.MarkDone: return "记做完";
                case ExitStep.NoteRoom: return "写提示房间";
                case ExitStep.BossCleared: return "记打通";
                case ExitStep.Leave: case ExitStep.LeaveCorridor: case ExitStep.LeaveShed: return "离开这间";
                case ExitStep.Route: return "画路线图";
                case ExitStep.DevRegress: return "回归房留下枪";
                case ExitStep.Capture: return "开缴获";
                case ExitStep.FinishDown: return "结算倒下";
                case ExitStep.FinishShed: return "结算撤离";
                case ExitStep.AmbushNote: return "记截击";
                case ExitStep.GatePassed: return "闸门算过了";
                case ExitStep.LandA: return "停到A";
                case ExitStep.LandB: return "停到B";
                case ExitStep.NoteCorridor: return "写提示过道";
                case ExitStep.NoteGate: return "写提示过闸";
                case ExitStep.ThenLeave: return "接着撤";
                default: throw new ArgumentOutOfRangeException("s", s, "收尾的这一步没有名字");
            }
        }


        public static List<string> Names(ExitStep s)
        {
            switch (s)
            {
                case ExitStep.RoomEnd: return TripMoments.Names(TripMoments.RoomEnd);
                case ExitStep.RoomDone: return TripMoments.Names(TripMoments.RoomDone);
                default: string n = Name(s); return n == null ? new List<string>() : new List<string> { n };
            }
        }
#endif
    }
}
