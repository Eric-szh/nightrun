using System.Diagnostics;
using UnityEngine;

namespace NightRun
{







    internal static class DragLag
    {
        private const int MaxLines = 30;

        private static int _depth;
        private static long _ourTicks, _t0;
        private static int _ourCalls;

        private static bool _was;
        private static string _what = "";
        private static float _pickMs, _pickOurMs, _sum, _worst, _ourSum, _idleAvg = -1f;
        private static int _pickCalls, _pickGc, _frames, _gc = -1, _lines;


        internal static void Enter() { if (_depth++ == 0) _t0 = Stopwatch.GetTimestamp(); }

        internal static void Leave()
        {
            if (_depth <= 0) { _depth = 0; return; }
            if (--_depth > 0) return;
            _ourTicks += Stopwatch.GetTimestamp() - _t0;
            _ourCalls++;
        }

        private static float Ms(long ticks) { return (float)(ticks * 1000.0 / Stopwatch.Frequency); }

#if !NR_RELEASE

        internal static float DevOurMs { get { return Ms(_ourTicks); } }
        internal static int DevOurCalls { get { return _ourCalls; } }
#endif


        internal static void Frame(float dt, bool dragging, GameItem item)
        {
            float ms = dt * 1000f;
            float ours = Ms(_ourTicks);
            int calls = _ourCalls;
            _ourTicks = 0; _ourCalls = 0; _depth = 0;
            int gc = System.GC.CollectionCount(0);
            int cleaned = _gc < 0 ? 0 : gc - _gc;
            _gc = gc;
            if (dt > 3f || !Application.isFocused) { _was = dragging; return; }

            if (dragging && !_was)
            {

                _what = item != null ? item.identifier : "";
                _pickMs = ms; _pickOurMs = ours; _pickCalls = calls; _pickGc = cleaned;
                _frames = 0; _sum = 0f; _worst = 0f; _ourSum = 0f;
            }
            else if (dragging)
            {
                _frames++;
                _sum += ms;
                _ourSum += ours;
                if (ms > _worst) _worst = ms;
            }
            else if (_was) Report();
            else _idleAvg = _idleAvg < 0f ? ms : _idleAvg * 0.95f + ms * 0.05f;
            _was = dragging;
        }

        private static void Report()
        {
            float avg = _frames > 0 ? _sum / _frames : 0f;
            if (_lines >= MaxLines || (_pickMs <= Hitch.SlowMs && _worst <= Hitch.SlowMs)) return;
            _lines++;
            ProbeLog.Line("[拖动] 拿起 " + _what + "：拿起那一帧 " + _pickMs.ToString("0") + "（其中长夜的拖放判断 " + _pickCalls + " 次共 " + _pickOurMs.ToString("0.0")
                + (_pickGc > 0 ? "，内存清理 " + _pickGc + " 次" : "") + "）；拖着 " + _frames + " 帧、平均 " + avg.ToString("0") + "、最长 " + _worst.ToString("0")
                + "（长夜每帧平均 " + (_frames > 0 ? _ourSum / _frames : 0f).ToString("0.0") + "）；没拖时平均一帧 " + (_idleAvg < 0f ? 0f : _idleAvg).ToString("0") + "（毫秒）");
        }
    }
}
