using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightRun
{









    internal static class SleepWatch
    {
        private const float WaitSec = 8f;
        private const int MaxLines = 8;
        private static readonly List<string> _errs = new List<string>();
        private static bool _hooked;
        private static DateTime _before;
        private static int _dayBefore;

        public static string Last = "";

        public static void OnGoingSleep()
        {
            if (SummaryView.IsOpen || RunSession.Active)
            {

                ProbeLog.Line("!! 睡觉时夜行还没收尾：结算窗口开着 " + SummaryView.IsOpen + "，在夜行里 " + RunSession.Active
                    + "，装备窗口 " + (GearWindow.DevWindow != null) + "，在店外 " + ModHelper.IsOutsideStore() + "；先关结算窗口");
                ProbeLog.Try("睡前关结算窗口", SummaryView.Close);
            }

            ProbeLog.Try("睡前：拿掉坏掉的物品", () => DeadItems.Purge("睡前"));
            Preview(out _before, out _dayBefore);
            _errs.Clear();
            Hook(true);
            ProbeLog.Line("[睡觉] 睡前：第 " + Day() + " 天，存档预览 " + _before.ToString("MM-dd HH:mm:ss") + " 第 " + _dayBefore + " 天");
            ModHelper.Delay(NightRunMod.Id, WaitSec, () => { ProbeLog.Try("睡觉：核对存档", Check); ProbeLog.Flush(); });
        }

        private static void Check()
        {
            Hook(false);
            DateTime after;
            int day;
            Preview(out after, out day);
            bool saved = after > _before;
            Last = (saved ? "[睡觉] 存档写上了" : "!! 睡觉后存档没写上") + "：第 " + Day() + " 天，存档预览 " + _before.ToString("MM-dd HH:mm:ss") + " → "
                + after.ToString("MM-dd HH:mm:ss") + "，第 " + _dayBefore + " → " + day + " 天；这一段 Unity 日志报错 " + _errs.Count + " 条";
            ProbeLog.Line(Last);
            foreach (string e in _errs) ProbeLog.Line("    " + e);
        }

        private static void OnLog(string msg, string stack, LogType type)
        {
            if (msg == null || _errs.Count >= MaxLines) return;
            if (!(type == LogType.Exception || type == LogType.Error || msg.Contains("threw"))) return;
            string first = (stack ?? "").Replace("\r", "").Split('\n')[0];
            _errs.Add(type + " " + msg.Replace("\n", " ") + (first != "" ? " @ " + first : ""));
        }

        private static void Hook(bool on)
        {
            if (on == _hooked) return;
            if (on) Application.logMessageReceived += OnLog; else Application.logMessageReceived -= OnLog;
            _hooked = on;
        }

        public static void Unhook() { Hook(false); }

        private static void Preview(out DateTime when, out int day)
        {
            when = DateTime.MinValue;
            day = -1;
            try
            {
                SavePreviewData p = SaveUIManager.GetPreview(PlayerStore.Instance.saveSlotId);
                if (p != null) { when = p.lastSaveDateTime; day = p.dayCount; }
            }
            catch (Exception) { }
        }

        private static int Day() { return StoreStation.Instance != null ? StoreStation.Instance.dayCounter : -1; }
    }
}
