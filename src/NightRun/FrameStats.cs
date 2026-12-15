using System.Text;
using UnityEngine;

namespace NightRun
{





    internal static class FrameStats
    {
        private const float Window = 60f;
        private const int Shop = 0, Night = 1, Still = 2, Moving = 3, Playing = 4, N = 5;
        private static readonly string[] Names = { "店里", "夜里不在战斗", "战斗站着", "战斗动鼠标", "战斗播动作" };
        private static readonly int[] _frames = new int[N], _slow = new int[N];
        private static readonly float[] _sum = new float[N], _worst = new float[N];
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
            int k = !RunSession.Active ? Shop : !BattleView.InBattle ? Night : BattleView.Playing ? Playing : moved ? Moving : Still;
            float ms = dt * 1000f;
            _frames[k]++;
            _sum[k] += ms;
            if (ms > _worst[k]) _worst[k] = ms;
            if (ms > Hitch.SlowMs) _slow[k]++;
            _time += dt;
            if (_time >= Window) Report();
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
                if (_frames[k] == 0) continue;
                s.Append(' ').Append(Names[k]).Append(' ').Append(_frames[k]).Append(" 帧、平均 ").Append((_sum[k] / _frames[k]).ToString("0.0"))
                 .Append("、最长 ").Append(_worst[k].ToString("0")).Append("、超时 ").Append(_slow[k]).Append(" 帧；");
                _frames[k] = 0; _slow[k] = 0; _sum[k] = 0f; _worst[k] = 0f;
            }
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
