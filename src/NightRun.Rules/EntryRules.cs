using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public struct EntryFacts
    {
        public bool Corridor, Gate, Rest, Done, Seen, Paid, Stop;
        public EntryFacts(bool corridor, bool gate, bool rest, bool done, bool seen, bool paid, bool stop = false)
        {
            Corridor = corridor; Gate = gate; Rest = rest; Done = done; Seen = seen; Paid = paid; Stop = stop;
        }
    }





    public enum EntryStep
    {

        Rubble, Ambush, Toll, Ground, CloseCapture, Arrive,
        Needs, TollOnly, BlueBlood, Food, Regain, NoRegain,
        Rest, PassRoom, MarkDone, NoteRest, NoteAgain, Leave, Route, Supplies, Open,
        MarkSeen, NoteStop, Stop,

        Guards, NewNode, PrizeBox, Boxes, AgainBoxes, CorrBig, CorrCapture, Visit, OpenCorr, NoteFight,
        Flush,
    }






    public enum OpenStep
    {
        Tools, Fabric, Keys, Laser, Casings, Grenades, Utility, Zap, Guns,
        Setup, SendHome, DevAlerted, Seed, Foreign, Build, Mask,
        Built, Prize, DataStart, DevBuilt, LogLines, CloseMap, Hooks, View, Lines,
        Flush,
    }


    public sealed class StepRow<T>
    {
        public readonly string Name;
        public readonly IReadOnlyList<Step<T>> Steps;
        public StepRow(string name, IReadOnlyList<Step<T>> steps) { Name = name; Steps = steps; }


        public StepRow<T> With(IReadOnlyList<Step<T>> steps) { return new StepRow<T>(Name, steps); }
    }






    public static class EntryRules
    {
        private static Step<EntryStep> S(EntryStep s, string guard = null) { return new Step<EntryStep>(s, guard); }
        private static Step<OpenStep> O(OpenStep s, string guard = null) { return new Step<OpenStep>(s, guard); }


        private static readonly Step<EntryStep>[] Walk =
        {
            S(EntryStep.Rubble), S(EntryStep.Ambush), S(EntryStep.Toll, "路费"), S(EntryStep.Ground, "地面换成这一间的"),
            S(EntryStep.CloseCapture), S(EntryStep.Arrive),
        };


        private static readonly Step<EntryStep>[] Fresh = { S(EntryStep.Needs), S(EntryStep.BlueBlood), S(EntryStep.Food), S(EntryStep.Regain) };


        private static readonly Step<EntryStep>[] Again = { S(EntryStep.TollOnly), S(EntryStep.NoRegain) };

        private static IReadOnlyList<Step<EntryStep>> Join(params Step<EntryStep>[][] parts)
        {
            var l = new List<Step<EntryStep>>();
            foreach (Step<EntryStep>[] p in parts) l.AddRange(p);
            return l.AsReadOnly();
        }

        public static readonly StepRow<EntryStep> RoomNew = new StepRow<EntryStep>("普通房", Join(Walk, Fresh, new[] { S(EntryStep.Open) }));

        public static readonly StepRow<EntryStep> RoomDone = new StepRow<EntryStep>("回到做完了的", Join(Walk, Again, new[] { S(EntryStep.Open) }));

        public static readonly StepRow<EntryStep> RestFirst = new StepRow<EntryStep>("休整房第一次", Join(Walk, Fresh, new[]
        {
            S(EntryStep.Rest), S(EntryStep.PassRoom), S(EntryStep.MarkDone), S(EntryStep.NoteRest), S(EntryStep.Leave), S(EntryStep.Route),
            S(EntryStep.Supplies, "休整房的补给"), S(EntryStep.Flush),
        }));

        public static readonly StepRow<EntryStep> RestAgain = new StepRow<EntryStep>("休整房再来", Join(Walk, Again, new[]
        {
            S(EntryStep.PassRoom), S(EntryStep.NoteAgain), S(EntryStep.Leave), S(EntryStep.Route), S(EntryStep.Flush),
        }));


        public static readonly StepRow<EntryStep> StopFirst = new StepRow<EntryStep>("不打仗的一站第一次", Join(Walk, Fresh, new[]
        {
            S(EntryStep.PassRoom), S(EntryStep.MarkSeen), S(EntryStep.NoteStop), S(EntryStep.Leave), S(EntryStep.Route), S(EntryStep.Stop), S(EntryStep.Flush),
        }));

        public static readonly StepRow<EntryStep> StopAgain = new StepRow<EntryStep>("不打仗的一站再来", Join(Walk, Again, new[]
        {
            S(EntryStep.PassRoom), S(EntryStep.NoteAgain), S(EntryStep.Leave), S(EntryStep.Route), S(EntryStep.Stop), S(EntryStep.Flush),
        }));

        private static readonly Step<EntryStep>[] CorrTail =
        {
            S(EntryStep.CorrCapture), S(EntryStep.Visit), S(EntryStep.OpenCorr), S(EntryStep.NoteFight), S(EntryStep.Flush),
        };

        public static readonly StepRow<EntryStep> CorrFirst = new StepRow<EntryStep>("普通过道第一次", Join(new[]
        {
            S(EntryStep.Guards), S(EntryStep.NewNode), S(EntryStep.Boxes, "过道房的箱子"),
        }, CorrTail));

        public static readonly StepRow<EntryStep> GateFirst = new StepRow<EntryStep>("闸门过道第一次", Join(new[]
        {
            S(EntryStep.Guards), S(EntryStep.NewNode), S(EntryStep.PrizeBox, "头奖箱"),
        }, CorrTail));


        public static readonly StepRow<EntryStep> CorrAgain = new StepRow<EntryStep>("过道再进", Join(new[] { S(EntryStep.Guards), S(EntryStep.AgainBoxes), S(EntryStep.CorrBig, "房间里留着的比地面大的缴获") }, CorrTail));


        public static readonly IReadOnlyList<StepRow<EntryStep>> All = new[] { RoomNew, RoomDone, RestFirst, RestAgain, StopFirst, StopAgain, CorrFirst, GateFirst, CorrAgain };


        public static StepRow<EntryStep> Of(EntryFacts f)
        {
            if (f.Corridor) return f.Seen ? CorrAgain : f.Gate ? GateFirst : CorrFirst;
            if (f.Rest) return f.Done ? RestAgain : RestFirst;
            if (f.Stop) return f.Seen ? StopAgain : StopFirst;
            return f.Done ? RoomDone : RoomNew;
        }

        private static IReadOnlyList<Step<OpenStep>> OpenSteps()
        {
            var l = new List<Step<OpenStep>>
            {
                O(OpenStep.Tools, "找开锁的工具"), O(OpenStep.Fabric, "数韧棉织物"), O(OpenStep.Keys, "数钥匙卡"), O(OpenStep.Laser, "看带没带玩具激光笔"),
                O(OpenStep.Casings, "数弹壳"), O(OpenStep.Grenades, "数 25 毫米榴弹"), O(OpenStep.Utility, "读辅助格"),
                O(OpenStep.Zap, "重读能量枪、电击武器的电池"), O(OpenStep.Guns, "进房间前重读枪"), O(OpenStep.Setup), O(OpenStep.SendHome, "放搬不走的东西"), O(OpenStep.DevAlerted), O(OpenStep.Seed),
                O(OpenStep.Foreign, "认别人 mod 的枪"), O(OpenStep.Build), O(OpenStep.Mask), O(OpenStep.Built), O(OpenStep.Prize, "难关房头奖"),
                O(OpenStep.DataStart), O(OpenStep.DevBuilt), O(OpenStep.LogLines), O(OpenStep.CloseMap), O(OpenStep.Hooks),
                O(OpenStep.View), O(OpenStep.Lines), O(OpenStep.Flush),
            };
            return l.AsReadOnly();
        }

        public static readonly StepRow<OpenStep> OpenRoom = new StepRow<OpenStep>("开对局（房间）", OpenSteps());
        public static readonly StepRow<OpenStep> OpenCorridor = new StepRow<OpenStep>("开对局（过道）", OpenSteps());


        public static StepRow<OpenStep> Open(bool corridor) { return corridor ? OpenCorridor : OpenRoom; }

#if !NR_RELEASE

        public static string Name(EntryStep s)
        {
            switch (s)
            {
                case EntryStep.Rubble: return "塌方";
                case EntryStep.Ambush: return "掷截击";
                case EntryStep.Toll: return "扣路费";
                case EntryStep.Ground: return "换地面";
                case EntryStep.CloseCapture: case EntryStep.CorrCapture: return "关缴获";
                case EntryStep.Arrive: return "走到";
                case EntryStep.Needs: return "进房扣饱食水分中毒";
                case EntryStep.TollOnly: return "只扣路费";
                case EntryStep.BlueBlood: return "蓝血";
                case EntryStep.Food: return "吃的回血";
                case EntryStep.Regain: return "回体力";
                case EntryStep.NoRegain: return "不回";
                case EntryStep.Rest: return "休整";
                case EntryStep.PassRoom: return "没有对局的房间算过一间";
                case EntryStep.MarkDone: return "记做完多算一间";
                case EntryStep.NoteRest: case EntryStep.NoteAgain: case EntryStep.NoteStop: return "写提示";
                case EntryStep.MarkSeen: return "记进过";
                case EntryStep.Stop: return "走到这一站";
                case EntryStep.Leave: return "离开";
                case EntryStep.Route: return "画路线图";
                case EntryStep.Supplies: return "开补给";
                case EntryStep.Open: case EntryStep.OpenCorr: return "开对局";
                case EntryStep.Guards: return "两道守卫";
                case EntryStep.NewNode: return "新建节点登记";
                case EntryStep.PrizeBox: return "队长头奖箱";
                case EntryStep.Boxes: return "抽普通箱子";
                case EntryStep.CorrBig: return "取留着的大件";
                case EntryStep.Visit: return "建访问数据记录进门";
                case EntryStep.NoteFight: return "记下这一场";
                case EntryStep.AgainBoxes: case EntryStep.Flush: return null;
                default: throw new ArgumentOutOfRangeException("s", s, "进房的这一步没有名字");
            }
        }

        public static string Name(OpenStep s)
        {
            switch (s)
            {
                case OpenStep.Tools: return "找开锁工具";
                case OpenStep.Fabric: return "数韧棉织物";
                case OpenStep.Keys: return "数钥匙卡";
                case OpenStep.Laser: return "看激光笔";
                case OpenStep.Casings: return "数弹壳";
                case OpenStep.Grenades: return "数25毫米榴弹";
                case OpenStep.Utility: return "读辅助格";
                case OpenStep.Zap: return "重读电击武器电池";
                case OpenStep.Guns: return "重读枪";
                case OpenStep.Setup: case OpenStep.Built: return null;
                case OpenStep.DevAlerted: return "开发一开局就知道你来了";
                case OpenStep.Seed: return "取对局种子";
                case OpenStep.Foreign: return "认别人mod的枪";
                case OpenStep.Build: return "建对局接追兵回调";
                case OpenStep.Mask: return "蒙面记一笔";
                case OpenStep.Prize: return "难关房头奖掷数";
                case OpenStep.DataStart: return "数据记录开录";
                case OpenStep.DevBuilt: return "开发建好战斗之后";
                case OpenStep.LogLines: return "写进房几行日志";
                case OpenStep.CloseMap: return "关路线图";
                case OpenStep.Hooks: return "接战斗画面回调";
                case OpenStep.View: return "开战斗画面";
                case OpenStep.Lines: return "写进门那几句";
                case OpenStep.SendHome: case OpenStep.Flush: return null;
                default: throw new ArgumentOutOfRangeException("s", s, "开对局的这一步没有名字");
            }
        }


        public static List<string> Names(StepRow<OpenStep> row, OpenStep s)
        {
            var l = new List<string>();
            if (s == OpenStep.Setup)
            {
                l.Add("房间设置");
                if (row.Name == OpenCorridor.Name) l.Add("过道改设置");
                l.AddRange(TripMoments.Names(TripMoments.RoomSetup));
            }
            else if (s == OpenStep.Built) l.AddRange(TripMoments.Names(TripMoments.RoomBuilt));
            else if (Name(s) != null) l.Add(Name(s));
            return l;
        }


        public static readonly string RubbleStop = "塌方停下", AmbushStop = "掷截击停下", NotThisAmbush = "不是这一次截住", TripChanged = "这一趟换了";
#endif
    }
}
