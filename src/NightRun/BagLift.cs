using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{






    internal sealed class BagLift
    {

        private const float Gap = 6f;

        private readonly RectTransform _frame;
        private readonly GameObject _bg;
        private readonly Image[] _edges;
        private readonly float _x, _top, _w, _h, _minTop;
        private readonly string _tag, _what;
        private readonly bool _backing;


        internal readonly RectTransform Root;
        internal float Lift { get; private set; }
        internal string Why { get; private set; }




        internal BagLift(RectTransform frame, float x, float top, float w, float h, float minTop, string tag, string what, bool backing = true)
        {
            _frame = frame; _x = x; _top = top; _w = w; _h = h; _minTop = minTop; _tag = tag; _what = what;
            Root = Ui.Rect(frame, "bar", 0f, 0f, frame.sizeDelta.x, frame.sizeDelta.y);
            RectTransform bg = Ui.Rect(Root, "bar_bg", x, top, w, h);
            Image img = bg.gameObject.AddComponent<Image>();
            img.color = Ui.PanelDark;
            img.raycastTarget = true;
            _edges = Ui.Frame(bg, 0f, 0f, w, h, 2f, Ui.Cyan);
            _bg = bg.gameObject;
            _bg.SetActive(false);
            _backing = backing;
            Why = "";
        }

        internal bool Alive { get { return Root != null && _frame != null; } }


        private float Target(out string why, out float winTop)
        {
            winTop = float.MaxValue;
            why = "";
            if (BagDock.Current != BagDock.Mode.Open || BagDrag.Moved) return 0f;
            float rowTop = RowTop(out why, out winTop);
            if (rowTop >= float.MaxValue) return 0f;
            return Mathf.Round(Mathf.Clamp(_top + _h + Gap - rowTop, 0f, Mathf.Max(0f, _top - _minTop)));
        }


        internal void Place()
        {
            if (!Alive) return;
            string why;
            float winTop;
            float lift = Target(out why, out winTop);


            float bottom = _top + _h;
            float bgH = _h + Mathf.Round(Mathf.Clamp(winTop < float.MaxValue ? winTop - (bottom - lift) : 0f, 0f, lift));
            if (Mathf.Abs(lift - Lift) < 0.5f && Mathf.Abs(bgH - ((RectTransform)_bg.transform).sizeDelta.y) < 0.5f) return;
            Lift = lift;
            Root.anchoredPosition = new Vector2(0f, lift);
            _bg.SetActive(_backing && lift > 0f);
            SetBgHeight(bgH);
            Why = why;
            ProbeLog.Line(lift > 0f
                ? _tag + " 背包临时打开，" + _what + "上移 " + lift + "（底边到 " + (bottom - lift) + "，" + why + "，左边那块内容区单位）"
                : _tag + " " + _what + "回原位（背包 " + BagDock.Current + "）");
        }

        private void SetBgHeight(float h)
        {
            RectTransform bg = (RectTransform)_bg.transform;
            bg.sizeDelta = new Vector2(bg.sizeDelta.x, h);
            _edges[1].rectTransform.anchoredPosition = new Vector2(0f, -(h - 2f));
            for (int i = 2; i < 4; i++) _edges[i].rectTransform.sizeDelta = new Vector2(2f, h - 4f);
        }




        internal float TopScreenY(float extra = 0f)
        {
            string why;
            float winTop;
            float top = _top - extra - Target(out why, out winTop);
            Canvas dc = _frame.GetComponentInParent<Canvas>();
            Camera dcam = dc != null && dc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? dc.rootCanvas.worldCamera : null;
            return RectTransformUtility.WorldToScreenPoint(dcam, _frame.TransformPoint(new Vector3(0f, -top, 0f))).y;
        }





        internal static float FloorFor(RectTransform win, float ay, float ah, out bool barOpen)
        {
            float floor = ay - ah;
            float? bagTop = BagDock.VisibleTopIn(win);
            if (bagTop.HasValue && bagTop.Value < ay && bagTop.Value > floor) floor = bagTop.Value;
            float? barTop = OpenTopIn((RectTransform)win.parent);
            barOpen = barTop.HasValue;
            if (barTop.HasValue && barTop.Value < ay && barTop.Value > floor) floor = barTop.Value;
            return floor;
        }


        private static float? OpenTopIn(RectTransform parent)
        {
            float screenY;
            if (!BattleView.BarTopScreenY(out screenY) && !RouteView.BarTopScreenY(out screenY)) return null;
            Canvas fc = parent.GetComponentInParent<Canvas>();
            Camera fcam = fc != null && fc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? fc.rootCanvas.worldCamera : null;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(Screen.width / 2f, screenY), fcam, out local)) return null;
            return local.y - parent.rect.yMax;
        }






        private float RowTop(out string who, out float winTop)
        {
            who = "";
            float best = float.MaxValue;
            PixelWindow[] wins = { BagDock.Split ? null : BagDock.Bag, BagDock.Split ? GearWindow.Window : null, TrashWindow.Shown ? TrashWindow.Window : null };
            string[] names = { "外出窗口", "装备窗口", "销毁窗口" };
            for (int i = 0; i < wins.Length; i++)
            {
                PixelWindow w = wins[i];
                RectTransform rt = w != null ? w.rectTransform : null;
                if (rt == null || !rt.gameObject.activeInHierarchy || !w.IsVisible()) continue;
                Vector2 a, c;
                if (!ToFrame(rt, rt.TransformPoint(Vector3.zero), out a) || !ToFrame(rt, rt.TransformPoint(new Vector3(w.widthPixels, -w.heightPixels, 0f)), out c)) continue;
                TakeTop(names[i], a, c, ref best, ref who);
            }
            winTop = best;
            RectTransform btn = BagCloseButton.ButtonRect;
            if (btn != null && btn.gameObject.activeInHierarchy)
            {
                var k = new Vector3[4];
                btn.GetWorldCorners(k);
                Vector2 a, c;
                if (ToFrame(btn, k[1], out a) && ToFrame(btn, k[3], out c)) TakeTop("关闭按钮", a, c, ref best, ref who);
            }
            return best;
        }

        private void TakeTop(string name, Vector2 a, Vector2 c, ref float best, ref string who)
        {
            float left = Mathf.Min(a.x, c.x), right = Mathf.Max(a.x, c.x), top = Mathf.Min(a.y, c.y);
            if (right <= _x || left >= _x + _w) return;
            if (top >= best) return;
            best = top;
            who = name + "顶边 " + Mathf.Round(top);
        }


        internal bool ToFrame(RectTransform from, Vector3 world, out Vector2 p)
        {
            p = Vector2.zero;
            Canvas fc = from.GetComponentInParent<Canvas>();
            Camera fcam = fc != null && fc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? fc.rootCanvas.worldCamera : null;
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(fcam, world);
            Canvas dc = _frame.GetComponentInParent<Canvas>();
            Camera dcam = dc != null && dc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? dc.rootCanvas.worldCamera : null;
            Vector2 lp;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_frame, sp, dcam, out lp)) return false;
            p = new Vector2(lp.x, -lp.y);
            return true;
        }
    }
}
