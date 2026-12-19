using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace NightRun
{



    internal static partial class TargetBoard
    {
        private const string ScheduleKey = "nightrun.schedule";

        private static List<ScheduleNight> _schedule = new List<ScheduleNight>();


        private static string _devSchedule = "";
        internal static bool DevScheduleReal;

        private static bool ScheduleInMemory { get { return (DevAutoTest.Active || DevInspect.Running) && !DevScheduleReal; } }

        private static string ReadSchedule()
        {
            if (ScheduleInMemory) return _devSchedule;
            if (StoreStation.Instance == null) return "";
            return ModHelper.GetModData(NightRunMod.Id, ScheduleKey, "") ?? "";
        }

        private static void WriteSchedule(string text)
        {
            if (ScheduleInMemory) { _devSchedule = text; return; }
            if (StoreStation.Instance == null) return;
            ModHelper.SetModData(NightRunMod.Id, ScheduleKey, text);
            ProbeLog.Line("[排班] " + text.Replace("nightrun.", ""));
        }


        public static bool OpenNight(string id, int offset)
        {
            LocationCard card = ById(id);
            if (card == null || !card.Open || offset < 0 || offset >= Schedule.Nights) return false;
            LocationCard[] _ = Cards;
            if (offset >= _schedule.Count || _schedule[offset].Open.Contains(id)) return false;
            _schedule[offset].Open.Add(id);
            _schedule[offset].Edited = true;
            WriteSchedule(Schedule.Format(_schedule));
            ForgetTonight();
            ProbeLog.Try("交通图：今晚不开放", TransitNotice.Sync);
            return true;
        }


        internal static bool[] Nights(LocationCard card)
        {
            bool closedTonight = Closed(card);
            var open = new bool[Schedule.Nights];
            for (int i = 0; i < open.Length && i < _schedule.Count; i++) open[i] = _schedule[i].Open.Contains(card.Id);
            open[0] = !closedTonight;
            return open;
        }

        internal static string NightName(int offset)
        {
            if (offset == 0) return Loc.T("nightrun.board.sched_tonight");
            if (offset == 1) return Loc.T("nightrun.board.sched_tomorrow");
            return Loc.T("nightrun.board.sched_nth", offset + 1);
        }

        private const float NightW = 58f, NightH = 26f, NightGap = 4f, NameGap = 12f;


        private static float ScheduleRow(RectTransform win, float ix, float y, float iw, int shade, LocationCard card)
        {
            bool[] open = Nights(card);
            string name = Loc.T("nightrun.board.row_schedule");
            TextMeshProUGUI label, unused;
            float next = Ui.Row(win, ix, y, iw, shade, name, "", Ui.White, out label, out unused);

            float used = 12f + Mathf.Ceil(label.GetPreferredValues(name, 4000f, 0f).x) + NameGap;
            float w = Mathf.Min(NightW, Mathf.Floor((iw - 8f - used - (open.Length - 1) * NightGap) / open.Length));
            float x = ix + iw - 8f - (open.Length * w + (open.Length - 1) * NightGap), top = y + (Ui.RowH - NightH) / 2f;
            var said = new List<string>();
            for (int i = 0; i < open.Length; i++, x += w + NightGap)
            {
                Ui.Box(win, x, top, w, NightH, open[i] ? Ui.SecHead : Ui.WinEdge);
                if (open[i]) Ui.Frame(win, x, top, w, NightH, 2f, Ui.Cyan);
                Ui.Text(win, x, top, w, NightH, 13f, TextAlignmentOptions.Center, open[i] ? Ui.White : Ui.Dim, NightName(i)).enableWordWrapping = false;
                said.Add(NightName(i) + (open[i] ? "开" : "关"));
            }
            _devTexts.Add("情报 " + name + "｜" + string.Join(" ", said.ToArray()));
            string tip = Loc.T("nightrun.board.sched_tip");
            float rx = ix, ry = y, rh = next - Ui.RowGap - y;
            Image hit = Ui.Box(win, rx, ry, iw, rh, new Color(1f, 1f, 1f, 0f), true);
            hit.gameObject.AddComponent<RowHover>().OnHover = on => { if (on) TipBox.Show(_tip, tip, rx, ry, iw, rh, WinW, WinH); else TipBox.Clear(_tip); };
            return next;
        }

        internal static void DevResetSchedule() { _devSchedule = ""; DevScheduleReal = false; _schedule = new List<ScheduleNight>(); ForgetTonight(); }

#if !NR_RELEASE

        internal static string DevScheduleText() { ForgetTonight(); LocationCard[] _ = Cards; return Schedule.Format(_schedule); }

        internal static string DevStoredSchedule() { return ModHelper.GetModData(NightRunMod.Id, ScheduleKey, "") ?? ""; }
#endif
    }
}
