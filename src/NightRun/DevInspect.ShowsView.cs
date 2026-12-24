#if !NR_RELEASE
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{
    internal static partial class BattleView
    {

        internal static Rect DevFloatOn(int unitId, string text)
        {
            _landEnd = -1;
            _landFloats.Clear();
            LandFloat(unitId, text, Ui.Cyan);
            return DevLastFloat();
        }


        internal static List<Rect> DevFloatBurst(int unitId, params string[] texts)
        {
            _landEnd = int.MaxValue;
            _landFloats.Clear();
            var l = new List<Rect>();
            foreach (string s in texts) { LandFloat(unitId, s, Ui.Cyan); l.Add(DevLastFloat()); }
            _landEnd = -1;
            return l;
        }

        private static Rect DevLastFloat()
        {
            Transform t = _fxLayer.GetChild(_fxLayer.childCount - 1);
            Floater fl = t.GetComponent<Floater>();
            fl.enabled = false;
            var tx = t.GetComponent<TextMeshProUGUI>();
            var rt = (RectTransform)t;
            Vector2 pref = tx.GetPreferredValues(tx.text, rt.sizeDelta.x, 0f);
            float cx = rt.anchoredPosition.x + rt.sizeDelta.x / 2f, cy = -rt.anchoredPosition.y + rt.sizeDelta.y / 2f;
            return Rect.MinMaxRect(cx - pref.x / 2f, cy - pref.y / 2f - fl.Rise, cx + pref.x / 2f, cy + pref.y / 2f);
        }

        internal static float DevCellBottom(Pos c) { return Center(c).y + _cell / 2f; }

        internal static void DevFloatClear()
        {
            if (_fxLayer == null) return;
            foreach (Floater f in _fxLayer.GetComponentsInChildren<Floater>()) if (!f.enabled) Object.DestroyImmediate(f.gameObject);
        }


        internal static bool DevTrapDrawnAt(Pos c)
        {
            Sprite s = TrapSprite();
            Vector2 at = Center(c);
            foreach (Image img in _objectLayer.GetComponentsInChildren<Image>())
            {
                if (img.sprite != s) continue;
                RectTransform rt = img.rectTransform;
                float cx = rt.anchoredPosition.x + rt.sizeDelta.x / 2f, cy = -rt.anchoredPosition.y + rt.sizeDelta.y / 2f;
                if (Mathf.Abs(cx - at.x) < _cell / 2f && Mathf.Abs(cy - at.y) < _cell / 2f) return true;
            }
            return false;
        }

        internal static string DevTrapInfo(Pos c) { return TrapInfo(c); }
    }

    internal static partial class RouteMap
    {

        internal static string DevMarkTexts()
        {
            var sb = new System.Text.StringBuilder();
            foreach (Mark m in _marks)
                if (m.Text != null) sb.Append('[').Append(m.Text.GetComponent<TextMeshProUGUI>().text).Append(']');
            return sb.ToString();
        }
    }
}
#endif
