using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightRun
{








    internal static class ErrorWatch
    {
        private const int MaxKinds = 200;
        private const int RepeatEvery = 50;
        private static readonly Dictionary<string, int> _count = new Dictionary<string, int>();
        private static readonly Dictionary<string, int> _reported = new Dictionary<string, int>();
        private static int _dropped;
        private static bool _hooked;

        public static void Hook()
        {
            if (_hooked) return;
            Application.logMessageReceived += OnLog;
            _hooked = true;
        }

        public static void Unhook()
        {
            if (!_hooked) return;
            Application.logMessageReceived -= OnLog;
            _hooked = false;
            FlushCounts("停用");
        }

        private static void OnLog(string msg, string stack, LogType type)
        {
            try
            {
                if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
                if (msg == null || msg.StartsWith("[NightRun]", StringComparison.Ordinal)) return;
                string first = (stack ?? "").Replace("\r", "").Split('\n')[0];
                string flat = msg.Replace("\r", "").Replace("\n", " ");
                if (flat.Length > 300) flat = flat.Substring(0, 300) + "…";
                string key = flat + "|" + first;
                int n;
                if (!_count.TryGetValue(key, out n))
                {
                    if (_count.Count >= MaxKinds) { _dropped++; return; }
                    _count[key] = 1;
                    _reported[key] = 1;
                    ProbeLog.Line("[原版报错] " + type + " " + flat + (first != "" ? " @ " + first : ""));
                    return;
                }
                n++;
                _count[key] = n;
                if (n - _reported[key] >= RepeatEvery) WriteRepeat(key, n);
            }
            catch (Exception) { }
        }

        private static void WriteRepeat(string key, int n)
        {
            int was = _reported[key];
            _reported[key] = n;
            int bar = key.IndexOf('|');
            string head = bar >= 0 ? key.Substring(0, bar) : key;
            if (head.Length > 120) head = head.Substring(0, 120) + "…";
            ProbeLog.Line("[原版报错] 又出现 " + (n - was) + " 次（共 " + n + " 次）：" + head);
        }


        public static void FlushCounts(string when)
        {
            try
            {
                foreach (string key in new List<string>(_count.Keys))
                    if (_count[key] > _reported[key]) WriteRepeat(key, _count[key]);
                if (_dropped > 0)
                {
                    ProbeLog.Line("[原版报错] （" + when + "）句子种类已满 " + MaxKinds + "，另有 " + _dropped + " 条没记");
                    _dropped = 0;
                }
            }
            catch (Exception) { }
        }
    }
}
