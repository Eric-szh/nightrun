using System.Collections.Generic;
using System.Diagnostics;

namespace NightRun
{








    internal static class Hitch
    {
        public const float SlowMs = 70f;
        private const int MaxLines = 40;
        private const int N = 14;

        private static readonly string[] Names = { "日志落盘", "规则层", "重画", "播放一步", "重建人物", "其中拆旧", "其中画人", "其中地格和走位", "其中瞄准", "其中头顶图标", "其中右侧栏", "其中按钮和记录", "定时补拖放", "定时扫衬里" };
        public const int Flush = 0, Rules = 1, Redraw = 2, Play = 3, Rebuild = 4, ClearOld = 5, Units = 6, Tints = 7, Aim = 8, Heads = 9, Side = 10, Rest = 11, DragScan = 12, LiningScan = 13;
        private static int _gc = -1;


        internal static readonly double[] StatSum = new double[N];
        internal static readonly int[] StatCount = new int[N];
        internal static string Name(int k) { return Names[k]; }
        private static readonly double[] _acc = new double[N];
        private static int _lines;
        private static long _flushChars;
        private static string _piece = "";
        private static double _pieceMs;

        public static long Now() { return Stopwatch.GetTimestamp(); }

        internal static double Ms(long t0) { return (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency; }


        public static void Add(int k, long t0)
        {
            double ms = Ms(t0);
            _acc[k] += ms;
            StatSum[k] += ms;
            StatCount[k]++;
            DevSum[k] += ms;
            if (ms > DevMax[k]) DevMax[k] = ms;
#if !NR_RELEASE
            DevFrameParts.Ours(Names[k], ms);
#endif
        }


        public static void Piece(string name, long t0)
        {
            double ms = Ms(t0);
            if (ms > _pieceMs) { _pieceMs = ms; _piece = name; }
            if (ms > DevPieceMs) { DevPieceMs = ms; DevPiece = name; }
#if !NR_RELEASE
            DevFrameParts.Ours("播 " + name, ms);
#endif
        }


        public static void FlushSize(long chars) { _flushChars = chars; }


        public static void NewRoom() { _lines = 0; Reset(); }

        private static void Reset()
        {
            for (int i = 0; i < N; i++) _acc[i] = 0;
            _piece = ""; _pieceMs = 0;
        }


        public static void Frame(float dt, bool playing)
        {
            float ms = dt * 1000f;
            int gc = System.GC.CollectionCount(0);
            int cleaned = _gc < 0 ? 0 : gc - _gc;
            _gc = gc;
            DevFrames++;
            if (ms > 33f) DevOver33++;
            if (ms > DevMaxFrame) DevMaxFrame = ms;
            if (ms > SlowMs)
            {
                DevSlow++;
                if (_lines < MaxLines)
                {
                    _lines++;
                    var parts = new List<string>();
                    for (int i = 0; i < N; i++)
                    {
                        if (_acc[i] < 1.0) continue;
                        parts.Add(Names[i] + " " + _acc[i].ToString("0") + (i == Flush ? "（" + (_flushChars / 1024) + " K 字）" : ""));
                    }
                    if (_pieceMs >= 1.0) parts.Add("最慢的一件 " + _piece + " " + _pieceMs.ToString("0"));
                    if (cleaned > 0) parts.Add("内存清理 " + cleaned + " 次");
                    ProbeLog.Line("[卡顿] 一帧 " + ms.ToString("0") + " 毫秒（" + (playing ? "播放中" : "没在播") + "）：" + (parts.Count > 0 ? string.Join("，", parts) : "计时的几段都不到 1 毫秒"));
                }
            }
            Reset();
        }


        internal static readonly double[] DevSum = new double[N];
        internal static readonly double[] DevMax = new double[N];
        internal static float DevMaxFrame;
        internal static int DevFrames, DevSlow, DevOver33;
        internal static string DevPiece = "";
        internal static double DevPieceMs;

        internal static void DevClear()
        {
            for (int i = 0; i < N; i++) { DevSum[i] = 0; DevMax[i] = 0; }
            DevMaxFrame = 0; DevFrames = 0; DevSlow = 0; DevOver33 = 0; DevPiece = ""; DevPieceMs = 0;
        }

        internal static string DevText()
        {
            var parts = new List<string>();
            for (int i = 0; i < N; i++) parts.Add(Names[i] + " 合计 " + DevSum[i].ToString("0.0") + "、最长一次 " + DevMax[i].ToString("0.0"));
            return "最长一帧 " + DevMaxFrame.ToString("0") + " 毫秒（" + DevFrames + " 帧里超过 " + SlowMs + " 的 " + DevSlow + " 帧）；" + string.Join("；", parts)
                 + "；播放时最慢的一件 " + (DevPiece == "" ? "无" : DevPiece + " " + DevPieceMs.ToString("0.0")) + "（毫秒）";
        }
    }
}
