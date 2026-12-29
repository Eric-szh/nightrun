#if !NR_RELEASE
using UnityEngine;

namespace NightRun
{










    internal static class DevWindowOnly
    {
        private const string Arg = "-nightrun-window=";
        private static int _w, _h, _tries;
        private static float _checkAt = -10f, _applyAt = -10f;

        public static bool On { get { return _w > 0; } }


        public static void Boot()
        {
            if (!NightRunMod.Dev) return;
            string val = null;
            foreach (string a in System.Environment.GetCommandLineArgs())
            {
                if (a.StartsWith(Arg, System.StringComparison.OrdinalIgnoreCase)) val = a.Substring(Arg.Length);

                if (a == "-parentHWND") Application.runInBackground = true;
            }
            if (val == null) return;
            string[] p = val.Split('x', 'X');
            int w, h;
            if (p.Length != 2 || !int.TryParse(p[0], out w) || !int.TryParse(p[1], out h) || w < 320 || h < 180)
            {
                ProbeLog.Line("[固定窗口] 启动参数看不懂（" + val + "），不管窗口");
                return;
            }
            _w = w;
            _h = h;
            var go = new GameObject("nightrun_window_only");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<WindowOnlyTicker>();
            ProbeLog.Line("[固定窗口] 启动参数要 " + w + "×" + h + " 普通窗口（真鼠标测试，不进无人测试）");
        }

        internal static void Tick()
        {
            float t = Time.realtimeSinceStartup;
            if (t - _checkAt < 0.2f) return;
            _checkAt = t;
            if (Screen.fullScreenMode == FullScreenMode.Windowed && Screen.width == _w && Screen.height == _h) return;
            if (t - _applyAt < 1f) return;
            _applyAt = t;
            _tries++;
            ProbeLog.Line("[固定窗口] 窗口现在是 " + Screen.width + "×" + Screen.height + " " + Screen.fullScreenMode
                + "，改成 " + _w + "×" + _h + " 窗口（第 " + _tries + " 次）");
            Screen.SetResolution(_w, _h, FullScreenMode.Windowed);
        }
    }


    internal class WindowOnlyTicker : MonoBehaviour
    {
        private void Update()
        {
            ProbeLog.Try("固定窗口：每帧", DevWindowOnly.Tick);
        }
    }
}
#endif
