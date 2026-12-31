#if !NR_RELEASE
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.LowLevel;

namespace NightRun
{





    internal static class DevFrameParts
    {
        private struct Mark { }

        private sealed class One { public double Ms; public double[] Parts; public int Cleaned; public Dictionary<string, double> Ours; }

        private const double Slow = 16.0;
        private const int Keep = 4000, Shown = 4;
        private static readonly List<string> _names = new List<string>();
        private static readonly List<One> _all = new List<One>();
        private static double[] _parts;
        private static Dictionary<string, double> _ours = new Dictionary<string, double>();
        private static long _at, _from;
        private static int _gc;
        private static bool _on;

        internal static void Clear()
        {
            Install();
            _all.Clear();
            _on = true;
        }


        internal static void Ours(string what, double ms)
        {
            if (!_on) return;
            double was;
            _ours.TryGetValue(what, out was);
            _ours[what] = was + ms;
        }


        private static void Install()
        {
            PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop();
            if (loop.subSystemList.Any(s => s.subSystemList != null && s.subSystemList.Any(k => k.type == typeof(Mark)))) return;
            _names.Clear();
            for (int i = 0; i < loop.subSystemList.Length; i++)
            {
                PlayerLoopSystem[] was = loop.subSystemList[i].subSystemList;
                if (was == null) continue;
                var now = new List<PlayerLoopSystem>();
                foreach (PlayerLoopSystem s in was)
                {
                    int k = _names.Count;
                    _names.Add(loop.subSystemList[i].type.Name + "." + s.type.Name);
                    now.Add(s);
                    now.Add(new PlayerLoopSystem { type = typeof(Mark), updateDelegate = () => Lap(k) });
                }
                loop.subSystemList[i].subSystemList = now.ToArray();
            }
            _parts = new double[_names.Count];
            _at = _from = Stopwatch.GetTimestamp();
            PlayerLoop.SetPlayerLoop(loop);
        }

        private static double Ms(long ticks) { return ticks * 1000.0 / Stopwatch.Frequency; }

        private static void Lap(int k)
        {
            long now = Stopwatch.GetTimestamp();
            _parts[k] += Ms(now - _at);
            _at = now;
            if (k == _names.Count - 1) End(now);
        }

        private static void End(long now)
        {
            int gc = System.GC.CollectionCount(0);
            if (_on && _all.Count < Keep) _all.Add(new One { Ms = Ms(now - _from), Parts = (double[])_parts.Clone(), Cleaned = gc - _gc, Ours = _ours });
            _gc = gc;
            _from = now;
            _ours = new Dictionary<string, double>();
            System.Array.Clear(_parts, 0, _parts.Length);
        }

        private static double Middle(IEnumerable<double> all) { List<double> s = all.OrderBy(v => v).ToList(); return s[s.Count / 2]; }


        internal static string Text()
        {
            _on = false;
            List<One> all = _all.Skip(1).ToList();
            if (all.Count == 0) return "没记到帧";
            double[] usual = _names.Select((n, k) => Middle(all.Select(f => f.Parts[k]))).ToArray();
            var s = new StringBuilder("分段：" + all.Count + " 帧，中位 " + Middle(all.Select(f => f.Ms)).ToString("0.0") + " 毫秒，过 16 的 " + all.Count(f => f.Ms > Slow) + " 帧。平时：");
            s.Append(string.Join("，", Enumerable.Range(0, usual.Length).Where(k => usual[k] >= 0.3).OrderByDescending(k => usual[k]).Select(k => _names[k] + " " + usual[k].ToString("0.0")).ToArray()));
            foreach (One f in all.Where(f => f.Ms > Slow).OrderByDescending(f => f.Ms).Take(Shown))
            {
                s.Append("\n  第 ").Append(all.IndexOf(f)).Append(" 帧 ").Append(f.Ms.ToString("0.0")).Append("，内存清理 ").Append(f.Cleaned).Append(" 次：");
                s.Append(string.Join("，", Enumerable.Range(0, usual.Length).Where(k => f.Parts[k] >= 0.5).OrderByDescending(k => f.Parts[k]).Select(k => _names[k] + " " + f.Parts[k].ToString("0.0") + "（" + usual[k].ToString("0.0") + "）").ToArray()));
                s.Append("\n    长夜的：").Append(string.Join("，", f.Ours.Where(o => o.Value >= 0.3).OrderByDescending(o => o.Value).Select(o => o.Key + " " + o.Value.ToString("0.0")).ToArray()));
            }
            return s.ToString();
        }
    }
}
#endif
