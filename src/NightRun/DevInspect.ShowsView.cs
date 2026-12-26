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
            _landBeside.Clear();
            var l = new List<Rect>();
            foreach (string s in texts) { LandFloat(unitId, s, Ui.Cyan); l.Add(DevLastFloat()); }
            _landEnd = -1;
            return l;
        }


        internal static void DevFloatMix(int unitId, string grouped, params string[] singles)
        {
            _landEnd = int.MaxValue;
            _landFloats.Clear();
            _landBeside.Clear();
            LandFloat(unitId, grouped, Ui.Warn);
            _landEnd = -1;
            foreach (string s in singles) Floater.Spawn(_fxLayer, PosOf(unitId), Chest(PosOf(unitId)), s, Ui.Warn, _cell);
        }


        internal static List<Vector2> DevFloatShield(int unitId, int side, params string[] texts)
        {
            _landEnd = -1;
            _landFloats.Clear();
            _shieldSide[unitId] = side;
            var mids = new List<Vector2>();
            foreach (string s in texts)
            {
                LandFloat(unitId, s, Ui.Cyan);
                var rt = (RectTransform)_fxLayer.GetChild(_fxLayer.childCount - 1);
                mids.Add(new Vector2(rt.anchoredPosition.x + rt.sizeDelta.x / 2f, -rt.anchoredPosition.y + rt.sizeDelta.y / 2f));
            }
            _shieldSide.Remove(unitId);
            return mids;
        }

        internal static Vector2 DevCellMid(Pos c) { return Center(c); }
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

    internal static partial class RouteMap
    {
        internal static void DevShowTip(string tip) { ShowTip(true, tip, new Rect(600f, 300f, 80f, 30f)); }
    }

    internal static partial class BattleView
    {
        internal static void DevTipClear() { Clear(_tipLayer); Clear(_boxLayer); }

        internal static void DevCardShot(Unit u, CardDef c)
        {
            Rect drawn;
            SmallCard(_tipLayer, "nr_icon_move", null, Ui.Bad, false, CardNumbers(u, c) + "\n" + Loc.T("nightrun.card.fx_hobble", 1), "", 500f, 500f, false, 0f, out drawn);
        }

        private static List<string> DevLines(string text, float w, float size)
        {
            string shown = TipBox.NoBreak(text);
            TextMeshProUGUI t = Ui.Text(_tipLayer, 0f, 0f, w, 600f, size, TextAlignmentOptions.TopLeft, Ui.Ink, shown);
            t.ForceMeshUpdate();
            TMP_TextInfo info = t.textInfo;
            var lines = new List<string>();
            for (int i = 0; i < info.lineCount; i++)
            {
                var sb = new System.Text.StringBuilder();
                for (int c = info.lineInfo[i].firstCharacterIndex; c <= info.lineInfo[i].lastCharacterIndex && c < info.characterCount; c++) sb.Append(info.characterInfo[c].character);
                lines.Add(sb.ToString().Trim());
            }
            UnityEngine.Object.Destroy(t.gameObject);
            return lines;
        }


        internal static string DevBadLine(string text, bool on, float from, float to, System.Func<string, bool> bad)
        {
            for (float w = from; on && w <= to; w += 2f)
                foreach (string l in DevLines(text, w, 14f))
                    if (bad(l)) return "宽 " + w + "：" + l;
            return null;
        }

        internal static string DevLastLine(string text, float w)
        {
            List<string> l = DevLines(text, w, 14f);
            return l.Count == 0 ? "" : l[l.Count - 1];
        }


        internal static string DevTallRow(string name, float w, params string[] values)
        {
            float one = Ui.Row(_tipLayer, 0f, 0f, w, 0, name, "x", Ui.White);
            string tall = null;
            foreach (string v in values) if (tall == null && Ui.Row(_tipLayer, 0f, 0f, w, 0, name, v, Ui.White) > one + 0.5f) tall = v;
            Clear(_tipLayer);
            return tall;
        }


        internal static float DevNumShort(string s, float font)
        {
            TextMeshProUGUI t = Ui.Text(_tipLayer, 0f, 0f, 600f, 40f, font, TextAlignmentOptions.TopLeft, Ui.Ink, s);
            t.fontStyle = FontStyles.Bold;
            float w = t.GetPreferredValues(s, 4000f, 0f).x;
            UnityEngine.Object.Destroy(t.gameObject);
            return w - NumWidth(s, font);
        }


        internal static float DevOneLineSlack(string line)
        {
            int from = _boxLayer.childCount;
            InfoBox(new Pos(3, 3), new List<KeyValuePair<string, Color>> { new KeyValuePair<string, Color>(line, Ui.Ink) }, KeepScene());
            float box = 0f, text = 0f;
            for (int i = from; i < _boxLayer.childCount; i++)
            {
                Transform c = _boxLayer.GetChild(i);
                var t = c.GetComponent<TextMeshProUGUI>();
                if (t != null && t.text == line) text = t.GetPreferredValues(line, 4000f, 0f).x;
                if (box <= 0f && c.GetComponent<Image>() != null) box = ((RectTransform)c).sizeDelta.x;
            }
            return box - text;
        }


        internal static void DevFloatTwo(int unitId, string first, string second, float risen, out float gap, out float need)
        {
            DevFloatClear();
            _landEnd = -1;
            _landFloats.Clear();
            LandFloat(unitId, first, Ui.Cyan);
            var a = (RectTransform)_fxLayer.GetChild(_fxLayer.childCount - 1);
            a.GetComponent<Floater>().enabled = false;
            a.GetComponent<Floater>().DevRisen(risen * _cell);
            float y1 = a.anchoredPosition.y;
            LandFloat(unitId, second, Ui.Dim);
            var z = (RectTransform)_fxLayer.GetChild(_fxLayer.childCount - 1);
            Vector2 size = z.GetComponent<TextMeshProUGUI>().GetPreferredValues(second, z.sizeDelta.x, 0f);
            need = size.y * 0.8f;

            float wide = (size.x + a.GetComponent<TextMeshProUGUI>().GetPreferredValues(first, a.sizeDelta.x, 0f).x) / 2f;
            gap = Mathf.Abs(z.anchoredPosition.x - a.anchoredPosition.x) >= wide ? need : Mathf.Abs(z.anchoredPosition.y - y1);
            z.GetComponent<Floater>().enabled = false;
        }
    }
}
#endif
