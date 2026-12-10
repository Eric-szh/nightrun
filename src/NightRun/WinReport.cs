using System.Collections.Generic;
using UnityEngine;

namespace NightRun
{





    internal static class WinReport
    {

        private static readonly Dictionary<string, string> _last = new Dictionary<string, string>();


        internal static void Note(string name, RectTransform rt, string extra = null)
        {
            if (rt == null) return;
            ProbeLog.Try("记窗口位置 " + name, () =>
            {
                var c = new Vector3[4];
                rt.GetWorldCorners(c);
                Camera cam = CamOf(rt);
                Vector2 tl = RectTransformUtility.WorldToScreenPoint(cam, c[1]);
                Vector2 br = RectTransformUtility.WorldToScreenPoint(cam, c[3]);
                Write(name, tl.x, Screen.height - tl.y, br.x - tl.x, tl.y - br.y, extra);
            });
        }


        internal static void Note(string name, PixelWindow w, string extra = null)
        {
            if (w == null || w.rectTransform == null) return;
            ProbeLog.Try("记窗口位置 " + name, () =>
            {
                RectTransform rt = w.rectTransform;
                Camera cam = CamOf(rt);
                Vector3 p = rt.position;
                Vector2 tl = RectTransformUtility.WorldToScreenPoint(cam, p);

                Vector2 right = RectTransformUtility.WorldToScreenPoint(cam, p + new Vector3(w.widthPixels * rt.lossyScale.x, 0f, 0f));
                Vector2 down = RectTransformUtility.WorldToScreenPoint(cam, p - new Vector3(0f, w.heightPixels * rt.lossyScale.y, 0f));
                Write(name, tl.x, Screen.height - tl.y, right.x - tl.x, tl.y - down.y, extra);
            });
        }


        internal static void Closed(string name)
        {
            ProbeLog.Try("记窗口关闭 " + name, () =>
            {
                _shown.Remove(name);
                string last;
                if (_last.TryGetValue(name, out last) && last.StartsWith("关")) return;
                _last[name] = "关";
                ProbeLog.Line("[窗口] " + name + " 关 屏 " + Screen.width + "×" + Screen.height);
            });
        }

        private static readonly Dictionary<string, bool> _shown = new Dictionary<string, bool>();


        internal static void Visible(string name, bool on, string why = null)
        {
            ProbeLog.Try("记窗口显隐 " + name, () =>
            {
                bool last;
                if (_shown.TryGetValue(name, out last) && last == on) return;
                _shown[name] = on;
                ProbeLog.Line("[窗口] " + name + (on ? " 露出来" : " 藏起来") + (string.IsNullOrEmpty(why) ? "" : "（" + why + "）"));
            });
        }


        internal static void Forget() { _last.Clear(); }

        private static Camera CamOf(RectTransform rt)
        {
            Canvas cv = rt.GetComponentInParent<Canvas>();
            return cv != null && cv.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? cv.rootCanvas.worldCamera : null;
        }

        private static void Write(string name, float x, float y, float w, float h, string extra)
        {

            var out_ = new List<string>();
            if (x < -0.5f) out_.Add("左 " + Mathf.Round(-x));
            if (y < -0.5f) out_.Add("上 " + Mathf.Round(-y));
            if (x + w > Screen.width + 0.5f) out_.Add("右 " + Mathf.Round(x + w - Screen.width));
            if (y + h > Screen.height + 0.5f) out_.Add("下 " + Mathf.Round(y + h - Screen.height));
            string rect = "(" + Mathf.Round(x) + "," + Mathf.Round(y) + "," + Mathf.Round(w) + "," + Mathf.Round(h) + ")";
            string off = out_.Count == 0 ? "没出屏" : "出屏 " + string.Join("、", out_.ToArray());
            string key = "开|" + rect + "|" + Screen.width + "x" + Screen.height + "|" + off + "|" + extra;
            string last;
            bool wasOpen = _last.TryGetValue(name, out last) && last.StartsWith("开");
            if (last == key) return;
            _last[name] = key;
            ProbeLog.Line("[窗口] " + name + " " + (wasOpen ? "布局变了" : "开") + " " + rect + " 屏 " + Screen.width + "×" + Screen.height + " " + off + (string.IsNullOrEmpty(extra) ? "" : "；" + extra));
        }
    }
}
