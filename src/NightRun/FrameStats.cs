using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace NightRun
{









    internal static class FrameStats
    {
        private const float Window = 60f;

        private const float LagMs = 33f;
        private const int Shop = 0, Night = 1, Still = 2, Moving = 3, Playing = 4, Shoulder = 5, N = 6;
        private static readonly string[] Names = { "店里", "夜里不在战斗", "战斗站着", "战斗动鼠标", "战斗播动作", "越肩镜头里" };

        private static readonly string[] Keys = { null, "night", "battle_still", "battle_mouse", "battle_playing", "battle_shoulder" };


        private struct Tally
        {
            public int Frames, OverLag, OverSlow;
            public double Sum;
            public float Worst;

            public void Add(float ms)
            {
                Frames++;
                Sum += ms;
                if (ms > Worst) Worst = ms;
                if (ms > LagMs) OverLag++;
                if (ms > Hitch.SlowMs) OverSlow++;
            }
        }

        private static readonly Tally[] _minute = new Tally[N], _trip = new Tally[N];
        private static float _time;
        private static int _gc = -1;
        private static Vector3 _mouse;
        private static bool _toldMachine;

        public static void Tick(float dt)
        {
            Vector3 mouse = Input.mousePosition;
            bool moved = mouse != _mouse;
            _mouse = mouse;
            if (dt > 3f || !Application.isFocused) return;
            if (_gc < 0) _gc = System.GC.CollectionCount(0);
            int k = !RunSession.Active ? Shop : !BattleView.InBattle ? Night : BattleView.InShoulder ? Shoulder : BattleView.Playing ? Playing : moved ? Moving : Still;
            float ms = dt * 1000f;
            _minute[k].Add(ms);
            if (k != Shop) _trip[k].Add(ms);
            _time += dt;
            if (_time >= Window) Report();
        }


        internal static void ResetTrip() { Array.Clear(_trip, 0, N); }


        internal static Dictionary<string, object> TripRecord()
        {
            var d = new Dictionary<string, object>();
            for (int k = 0; k < N; k++)
            {
                Tally t = _trip[k];
                if (t.Frames == 0) continue;
                d[Keys[k]] = DataRec.Obj("frames", t.Frames, "avg_ms", Math.Round(t.Sum / t.Frames, 1), "max_ms", Math.Round((double)t.Worst, 1),
                    "over_33ms", t.OverLag, "over_70ms", t.OverSlow);
            }
            return d;
        }

        private static void Report()
        {
            var s = new StringBuilder("[帧率]");
            if (!_toldMachine)
            {
                _toldMachine = true;
                s.Append(" 内存条 ").Append(SystemInfo.systemMemorySize).Append(" MB，屏幕 ").Append(Screen.width).Append('x').Append(Screen.height)
                 .Append(' ').Append(Screen.currentResolution.refreshRate).Append(" Hz；");
            }
            for (int k = 0; k < N; k++)
            {
                Tally t = _minute[k];
                if (t.Frames == 0) continue;
                s.Append(' ').Append(Names[k]).Append(' ').Append(t.Frames).Append(" 帧、平均 ").Append((t.Sum / t.Frames).ToString("0.0"))
                 .Append("、最长 ").Append(t.Worst.ToString("0")).Append("、超时 ").Append(t.OverSlow).Append(" 帧；");
            }
            Array.Clear(_minute, 0, N);
            int gc = System.GC.CollectionCount(0);
            s.Append(" 内存清理 ").Append(gc - _gc).Append(" 次、游戏占 ").Append(System.GC.GetTotalMemory(false) / (1024 * 1024)).Append(" MB");
            _gc = gc;
            for (int i = 0; i < Hitch.StatSum.Length; i++)
            {
                if (Hitch.StatCount[i] == 0) continue;
                s.Append("；").Append(Hitch.Name(i)).Append(' ').Append(Hitch.StatCount[i]).Append(" 次均 ").Append((Hitch.StatSum[i] / Hitch.StatCount[i]).ToString("0.0"));
                Hitch.StatSum[i] = 0; Hitch.StatCount[i] = 0;
            }
            _time = 0f;
            ProbeLog.Line(s.Append("（毫秒）").ToString());
        }
    }
}
