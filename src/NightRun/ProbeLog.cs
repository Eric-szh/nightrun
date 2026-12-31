using System;
using System.Text;
using UnityEngine;

namespace NightRun
{





    internal static class ProbeLog
    {
        private static readonly StringBuilder Buffer = new StringBuilder();


        private static readonly string SessionFile =
            NightRunMod.Dev ? "probe_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt" : null;
        private static int _lines;


        public static string LastError = "";
        public static float LastErrorAt = -1f;

        public static void Line(string text)
        {
            string stamped = DateTime.Now.ToString("HH:mm:ss.fff") + "  " + text;
            Buffer.AppendLine(stamped);
            _lines++;
            if (!NightRunMod.Dev && Buffer.Length > Cap) Trim();

            if (NightRunMod.Dev || (text != null && text.StartsWith("!!", StringComparison.Ordinal)))
                Debug.Log("[NightRun] " + text);
            else Fresh.AppendLine(stamped);
            if (FlushEach && NightRunMod.Dev) Write();
        }


        internal static bool FlushEach;



        private const int Cap = 1500000, Head = 64000, Keep = 1000000;

        private static void Trim()
        {
            string all = Buffer.ToString();
            int from = NextLine(all, Head), to = NextLine(all, all.Length - Keep);
            if (to <= from) return;
            Buffer.Length = 0;
            Buffer.Append(all, 0, from);
            Buffer.Append(DateTime.Now.ToString("HH:mm:ss.fff")).Append("  …… 日志太长，中间省略 ").Append(to - from).Append(" 字 ……").AppendLine();
            Buffer.Append(all, to, all.Length - to);
        }


        private static int NextLine(string s, int at)
        {
            if (at <= 0) return 0;
            if (at >= s.Length) return s.Length;
            int n = s.IndexOf('\n', at);
            return n < 0 ? at : n + 1;
        }

        public static void Section(string title)
        {
            Line("");
            Line("===== " + title + " =====");
        }


        public static void Try(string name, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                LastError = name + " 失败: " + e.GetType().Name + ": " + e.Message;
                LastErrorAt = Time.realtimeSinceStartup;

                string at = "";
                if (e.StackTrace != null)
                {
                    string[] fr = e.StackTrace.Split('\n');
                    for (int i = 0; i < fr.Length && i < 3; i++) at += " | " + fr[i].Trim();
                }
                Line("!! " + LastError + at);
            }
        }

        private static bool _inStore;
        private static int _owedAt = -1;
        private static readonly StringBuilder Fresh = new StringBuilder();






        public static void Flush()
        {
            if (!_inStore || Watched && !BattleView.IsOpen) { Write(); return; }
            _owedAt = Time.frameCount;
            if (Fresh.Length == 0) return;
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", "[NightRun]\n" + Fresh);
            Fresh.Length = 0;
        }


        private static bool Watched { get { return DevWatched || DevAutoTest.Active; } }
        internal static bool DevWatched = false;


        internal static void WriteOwed()
        {
            if (_owedAt >= 0 && Watched && Time.frameCount > _owedAt + 2 && BattleView.Resting) Write();
        }


        internal static void SettleOwed() { if (_owedAt >= 0 || Fresh.Length > 0) Write(); }

        internal static void Hook()
        {
            Application.focusChanged += OnFocus;
            Application.quitting += SettleOwed;
            ModHook.OnWakingUpLate += SettleOwed;
        }

        internal static void Unhook()
        {
            Application.focusChanged -= OnFocus;
            Application.quitting -= SettleOwed;
            ModHook.OnWakingUpLate -= SettleOwed;
            Write();
        }


        internal static void OnScene(bool menu) { SettleOwed(); _inStore = !menu; }
        private static void OnFocus(bool on) { if (!on) SettleOwed(); }


        internal static void Write()
        {
            _owedAt = -1;
            Fresh.Length = 0;
            long t0 = Hitch.Now();
            try
            {
                string all = Buffer.ToString();
                Hitch.FlushSize(all.Length);
                if (SessionFile != null) ModHelper.WriteModDataFileText(NightRunMod.Id, SessionFile, all);
                ModHelper.WriteModDataFileText(NightRunMod.Id, "probe_latest.txt", all);
            }
            catch (Exception e)
            {
                Debug.Log("[NightRun] 写日志文件失败: " + e.GetType().Name + ": " + e.Message);
            }
            finally { Hitch.Add(Hitch.Flush, t0); }
        }


        internal static int DevChars { get { return Buffer.Length; } }
        internal static void DevPad(int chars)
        {
            const string filler = "00:00:00.000  [垫] 模拟长时间游玩攒下的日志行，测落盘耗时用（看板 266）。0123456789abcdefghij";
            while (Buffer.Length < chars) Buffer.AppendLine(filler);
            if (Buffer.Length > Cap) Trim();
        }


        internal const int DevCap = Cap;

#if !NR_RELEASE

        internal static System.Collections.Generic.List<string> DevTail(int n, string grep)
        {
            string[] all = Buffer.ToString().Split('\n');
            var keep = new System.Collections.Generic.List<string>();
            foreach (string raw in all)
            {
                string s = raw.TrimEnd('\r');
                if (s.Length == 0) continue;
                if (!string.IsNullOrEmpty(grep) && s.IndexOf(grep, StringComparison.OrdinalIgnoreCase) < 0) continue;
                keep.Add(s);
            }
            if (n > 0 && keep.Count > n) keep.RemoveRange(0, keep.Count - n);
            return keep;
        }
#endif

        public static void WriteSideFile(string name, string content)
        {
            try
            {
                ModHelper.WriteModDataFileText(NightRunMod.Id, name, content);
                Line("已写出附件 " + name + "（" + content.Length + " 字符）");
            }
            catch (Exception e)
            {
                Line("!! 写附件 " + name + " 失败: " + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
