using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;

namespace NightRun
{






    internal static class PerfMeter
    {
#if !NR_RELEASE
        private sealed class Slot { public long Calls, Ticks, Max; }

        private static readonly Dictionary<string, Slot> _slots = new Dictionary<string, Slot>();
        private static int _fromFrame;
        private static float _fromTime;
#endif

        internal static long Now()
        {
#if !NR_RELEASE
            return Stopwatch.GetTimestamp();
#else
            return 0L;
#endif
        }

        internal static void Add(string key, long t0)
        {
#if !NR_RELEASE
            long t = Stopwatch.GetTimestamp() - t0;
            Slot s;
            if (!_slots.TryGetValue(key, out s)) _slots[key] = s = new Slot();
            s.Calls++;
            s.Ticks += t;
            if (t > s.Max) s.Max = t;
            DevFrameParts.Ours(key, t * 1000.0 / Stopwatch.Frequency);
#endif
        }

#if !NR_RELEASE
        internal static void Reset()
        {
            _slots.Clear();
            _fromFrame = Time.frameCount;
            _fromTime = Time.realtimeSinceStartup;
        }


        internal static string Report()
        {
            int frames = Mathf.Max(1, Time.frameCount - _fromFrame);
            double perTick = 1000.0 / Stopwatch.Frequency;
            var keys = new List<string>(_slots.Keys);
            keys.Sort((a, b) => _slots[b].Ticks.CompareTo(_slots[a].Ticks));
            double sum = 0;
            var rows = new StringBuilder();
            foreach (string k in keys)
            {
                Slot s = _slots[k];
                double each = s.Ticks * perTick / frames;
                if (!k.StartsWith("其中")) sum += each;
                rows.Append("\n        ").Append(k).Append("：每帧 ").Append(each.ToString("0.0000")).Append(" ms；调了 ").Append(s.Calls)
                    .Append(" 次，一次平均 ").Append((s.Ticks * perTick / System.Math.Max(1L, s.Calls)).ToString("0.0000"))
                    .Append(" ms、最长 ").Append((s.Max * perTick).ToString("0.000")).Append(" ms");
            }
            return frames + " 帧、平均一帧 " + ((Time.realtimeSinceStartup - _fromTime) * 1000f / frames).ToString("0.00")
                 + " ms；长夜每帧合计 " + sum.ToString("0.0000") + " ms" + rows;
        }
#endif
    }
}
