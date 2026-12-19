#if !NR_RELEASE
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NightRun
{





    internal static class DevBarCheck
    {

        internal static bool LastClear, LastHintOurs, LastEndOurs, LastInScreen;

        internal static bool BarOk(out string line)
        {
            line = "";
            RectTransform hint = BattleView.DevHintRect;
            GameObject end = BattleView.DevEndButton;
            if (hint == null || end == null || EventSystem.current == null) { line = "量不到提示行或结束回合按钮"; return false; }
            Rect h = ScreenBox(hint), e = ScreenBox((RectTransform)end.transform);
            float barLeft = Mathf.Min(h.xMin, e.xMin), barRight = Mathf.Max(h.xMax, e.xMax), barBottom = Mathf.Max(h.yMax, e.yMax);
            float top = float.MaxValue;
            string who = "没有";
            var boxes = new List<KeyValuePair<string, Rect>>();

            PixelWindow[] wins = { BagDock.Split ? null : BagDock.Bag, BagDock.Split ? GearWindow.Window : null, TrashWindow.Shown ? TrashWindow.Window : null };
            string[] names = { "外出窗口", "装备窗口", "销毁窗口" };
            for (int i = 0; i < wins.Length; i++)
            {
                PixelWindow w = wins[i];
                RectTransform rt = w != null ? w.rectTransform : null;
                if (rt == null || !rt.gameObject.activeInHierarchy || !w.IsVisible()) continue;
                Vector2 a = Scr(rt, rt.TransformPoint(Vector3.zero)), c = Scr(rt, rt.TransformPoint(new Vector3(w.widthPixels, -w.heightPixels, 0f)));
                boxes.Add(new KeyValuePair<string, Rect>(names[i], Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y))));
            }
            RectTransform cb = BagCloseButton.ButtonRect;
            if (cb != null && cb.gameObject.activeInHierarchy) boxes.Add(new KeyValuePair<string, Rect>("关闭按钮", ScreenBox(cb)));
            foreach (var kv in boxes)
            {
                if (kv.Value.xMax <= barLeft || kv.Value.xMin >= barRight) continue;
                if (kv.Value.yMin < top) { top = kv.Value.yMin; who = kv.Key + "顶边 " + Mathf.Round(top); }
            }
            bool clear = barBottom <= top + 1f;
            GameObject hTop = TopAt(h.center), eTop = TopAt(e.center);
            RectTransform slab = BattleView.DevMapSlab;
            bool hOk = hTop != null && slab != null && hTop.transform.IsChildOf(slab);
            bool eOk = eTop != null && (eTop == end || eTop.transform.IsChildOf(end.transform));
            LastClear = clear; LastHintOurs = hOk; LastEndOurs = eOk;
            LastInScreen = Mathf.Min(h.yMin, e.yMin) >= -1f && barBottom <= Screen.height + 1f && Mathf.Min(h.xMin, e.xMin) >= -1f && barRight <= Screen.width + 1f;
            line = "底栏：提示行 y " + Mathf.Round(h.yMin) + "–" + Mathf.Round(h.yMax) + "、结束回合按钮 y " + Mathf.Round(e.yMin) + "–" + Mathf.Round(e.yMax) + "（屏幕像素）；那一排最高的 " + who
                + (clear ? "，底栏在它上面" : "，底栏被盖住") + "；上移 " + BattleView.DevBarLift + "（" + (BattleView.DevBarLiftWhy == "" ? "没上移" : BattleView.DevBarLiftWhy) + "）"
                + "；提示行中间最上层 " + (hTop != null ? DevLayoutExport.DevPath(hTop.transform, 2) : "什么都没有") + (hOk ? "（是我们的）" : "（不是我们的）")
                + "；结束回合按钮中心最上层 " + (eTop != null ? DevLayoutExport.DevPath(eTop.transform, 2) : "什么都没有") + (eOk ? "（是按钮）" : "（不是按钮）");
            return clear && hOk && eOk;
        }


        private static Rect ScreenBox(RectTransform rt)
        {
            var k = new Vector3[4];
            rt.GetWorldCorners(k);
            Vector2 a = Scr(rt, k[0]), c = Scr(rt, k[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
        }


        private static Vector2 Scr(RectTransform from, Vector3 world)
        {
            Canvas c = from.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
            Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, world);
            return new Vector2(p.x, Screen.height - p.y);
        }


        private static GameObject TopAt(Vector2 p)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = new Vector2(p.x, Screen.height - p.y) }, hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
        }
    }
}
#endif
