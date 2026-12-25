using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal static class UseMenu
    {
        private static GameObject _holder;
        private static List<string> _labels;
        private static List<Action> _picks;
        private static Func<bool> _stillHere;
        private static int _token;

        public static bool IsOpen { get { return _holder != null; } }

        public static void Close()
        {
            _token++;
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
            _holder = null;
            _labels = null;
            _picks = null;
            _stillHere = null;
        }


        public static void Open(string title, List<string> labels, List<Action> picks, Func<bool> stillHere)
        {
            Close();
            RectTransform drt = Ui.Layer("nightrun_usemenu", out _holder);
            if (drt == null) return;

            RectTransform host = Ui.Host();
            if (host != null)
            {
                _holder.transform.SetParent(host.parent, false);
                _holder.transform.SetAsLastSibling();
                drt.localScale = host.localScale;
            }
            _labels = labels;
            _picks = picks;
            _stillHere = stillHere;

            const float rowH = 38f, pad = 6f, titleH = 26f, titleSize = 15f, labelSize = 18f;
            float w = Mathf.Max(200f, TextW(title) * titleSize + 24f);
            foreach (string l in labels) w = Mathf.Max(w, TextW(l) * labelSize + 2f * pad + 24f);
            w = Mathf.Ceil(w);
            float h = titleH + (labels.Count + 1) * (rowH + pad) + pad;


            float x = 960f, y = 540f;
            Canvas canvas = drt.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(drt, Input.mousePosition, cam, out local)) { x = local.x + 960f + 12f; y = 540f - local.y - h - 12f; }
            x = Mathf.Round(Mathf.Clamp(x, 8f, 1920f - w - 8f));
            y = Mathf.Round(Mathf.Clamp(y, 8f, 1080f - h - 8f));

            Image back = Ui.Box(drt, -3000f, -3000f, 1920f + 6000f, 1080f + 6000f, new Color(0f, 0f, 0f, 0f), true);
            back.gameObject.AddComponent<ClickCatcher>().OnClick = Close;
            RectTransform box = Ui.Rect(drt, "menu", x, y, w, h);
            Ui.Box(box, -2f, -2f, w + 4f, h + 4f, Ui.Cyan, true);
            Ui.Box(box, 0f, 0f, w, h, Ui.Panel, true);
            Ui.Text(box, 8f, 2f, w - 12f, titleH, titleSize, TextAlignmentOptions.Left, Ui.Dim, title).enableWordWrapping = false;
            float ry = titleH;
            for (int i = 0; i < labels.Count; i++)
            {
                int k = i;
                Ui.Button(box, pad, ry, w - 2f * pad, rowH, labels[i], labelSize, () => Pick(k));
                ry += rowH + pad;
            }
            Ui.Button(box, pad, ry, w - 2f * pad, rowH, Loc.T("nightrun.common.cancel"), labelSize, Close);
            ProbeLog.Line("[吃喝菜单] 开了“" + title + "”：" + string.Join("｜", labels.ToArray()) + "；位置 x " + x + "、y " + y + "，宽 " + w + " 高 " + h);
            int token = _token;
            ModHelper.Delay(NightRunMod.Id, 0.3f, () => Watch(token));
        }

        private static float TextW(string s)
        {
            float u = 0f;
            foreach (char ch in s) u += ch < 0x2E80 ? 0.6f : 1f;
            return u;
        }

        private static void Watch(int token)
        {
            if (token != _token || _holder == null) return;
            if (_stillHere != null && !_stillHere()) { ProbeLog.Line("[吃喝菜单] 画面换了或东西不在了，收掉"); Close(); return; }
            ModHelper.Delay(NightRunMod.Id, 0.3f, () => Watch(token));
        }

        private static void Pick(int i)
        {
            if (_picks == null || i < 0 || i >= _picks.Count) return;
            Action act = _picks[i];
            bool here = _stillHere == null || _stillHere();
            string label = _labels[i];
            Close();
            ProbeLog.Line("[吃喝菜单] 点了“" + label + "”" + (here ? "" : "：画面换了或东西不在了，不做"));
            if (here) ProbeLog.Try("吃喝菜单", act);
            ProbeLog.Flush();
        }

#if !NR_RELEASE

        public static string DevRows { get { return _labels == null ? "" : string.Join("｜", _labels.ToArray()); } }


        public static bool DevPick(int i)
        {
            if (_picks == null || i < 0 || i >= _picks.Count) return false;
            Pick(i);
            return true;
        }
#endif
    }
}
