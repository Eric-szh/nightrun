#pragma warning disable CS0618
#if !NR_RELEASE
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using NightRunShared;

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static string _schedSaved = "";


        private static string SchedReal(System.Func<string> check)
        {
            TargetBoard.DevScheduleReal = true;
            try { return check(); }
            finally { TargetBoard.DevScheduleReal = false; TargetBoard.ForgetTonight(); }
        }


        private static string SchedEdit()
        {
            List<ScheduleNight> table = Schedule.Parse(TargetBoard.DevScheduleText());
            for (int i = 1; i < table.Count; i++)
                foreach (string id in table[i].Pool)
                    if (!table[i].Open.Contains(id) && TargetBoard.OpenNight(id, i)) return TargetBoard.DevStoredSchedule();
            return null;
        }

        private static bool SchedEdited(string text) { return Schedule.Parse(text).Exists(n => n.Edited); }

        private static string SchedFresh(string what)
        {
            string before = TargetBoard.DevStoredSchedule();
            string now = TargetBoard.DevScheduleText();
            List<ScheduleNight> t = Schedule.Parse(now);
            int day = StoreStation.Instance.dayCounter;
            bool ok = !SchedEdited(before) && t.Count == Schedule.Nights && t[0].Day == day && !SchedEdited(now) && TargetBoard.DevStoredSchedule() == now
                && string.Join(",", t[0].Open.ToArray()) == string.Join(",", Tonight.DrawSites(t[0].Pool, day, TargetBoard.BoardSlots).ToArray());
            return (ok ? "对" : "不对") + "：" + what + "，原来存的 [" + before + "]，排出 " + now;
        }

        private static void SchedEditCheck(string slug, string name, bool save)
        {
            MCheck(slug, name, () => SchedReal(() =>
            {
                string edited = SchedEdit();
                if (edited == null || !SchedEdited(edited) || TargetBoard.DevScheduleText() != edited) return "不对：改不成，或改过的又被重排了：" + edited;
                if (!save) return "对：改成 " + edited + "（不存档）";
                _schedSaved = edited;
                bool saved;
                string s = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[巡检·排班] " + t), out saved);
                return (saved ? "对" : "不对") + "：改成 " + edited + "；" + s;
            }));
        }


        private static void AddScheduleRowSteps()
        {
            foreach (bool closed in new[] { true, false })
            {
                bool shut = closed;
                _steps.Add(new Step
                {
                    Slug = shut ? "sched-row-closed" : "sched-row-open", Name = "浮窗'排班'一行：" + (shut ? "今晚没轮到的地点" : "鼠患储藏区"),
                    Look = "'今晚'一行下面是'排班'，右边 5 个小格'今晚、明晚、第 3 晚…'，开的那晚青框亮字，不开的暗；字不出格、不压行名，浮窗没顶出窗口",
                    Stage = () =>
                    {
                        if (!GaBoard(Sites.RatId)) return false;
                        if (shut && TargetBoard.DevSelectClosed() == null) return Fail("今晚没有灰着的地点");
                        RunSession.DevShowBoard();
                        return true;
                    },
                    Check = () =>
                    {
                        string head = "情报 " + Loc.T("nightrun.board.row_schedule") + "｜" + Loc.T("nightrun.board.sched_tonight");
                        string row = TargetBoard.DevTexts.FirstOrDefault(t => t.StartsWith(head));
                        bool ok = row != null && row.StartsWith(head + (TargetBoard.Closed(TargetBoard.Selected) ? "关" : "开"));
                        return (ok ? "对" : "不对") + "：" + row;
                    }
                });
            }
        }

        private static void AddScheduleSteps(string suite)
        {
            if (suite == "sched-a")
            {
                MCheck("sch-old", "旧存档没有排班表：读进来排出 5 晚，今晚不变", () => SchedReal(() => SchedFresh("旧存档")));
                SchedEditCheck("sch-unsaved", "改一晚，不存档", false);
            }
            else if (suite == "sched-b")
            {
                MCheck("sch-dropped", "重读档：没存档的改动不见了", () => SchedReal(() => SchedFresh("重读没存的档")));
                SchedEditCheck("sch-write", "改一晚，存档", true);
            }
            else if (suite == "sched-c")
                MCheck("sch-kept", "重读档：整张表和改过的那一晚都在", () => SchedReal(() =>
                {
                    string stored = TargetBoard.DevStoredSchedule(), now = TargetBoard.DevScheduleText();
                    bool ok = _schedSaved != "" && stored == _schedSaved && now == _schedSaved;
                    return (ok ? "对" : "不对") + "：读到 " + stored + "，应当是 " + _schedSaved;
                }));
            else if (suite == "newgame-sched")
                MCheck("sch-new", "换到新开的一局：上一个存档改过的晚上不串过来", () => SchedReal(() => SchedFresh("新开的一局")));
        }
    }
}
#endif
