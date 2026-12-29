using System;
using UnityEngine;
using NightRun.Rules;

namespace NightRun
{









    internal static class BagCloseButton
    {
        private static GameObject _holder;
        private static RectTransform _design;
        private static UiButton _btn;
        private static int _token;
        private static string _devWhere = "";


        private const float Gap = 8f, H = 34f;


        internal static bool Wanted
        {
            get { return BagDock.Night && BagDock.Current == BagDock.Mode.Open && !StoreShelf.IsOpen && !Counter.IsOpen && (RouteView.IsOpen || BattleView.IsOpen || TargetBoard.IsOpen); }
        }

        internal static bool Shown { get { return _holder != null && _btn != null; } }


        internal static RectTransform ButtonRect { get { return _btn != null ? (RectTransform)_btn.transform : null; } }


        internal static string DevWhere { get { return Shown ? _devWhere : "（没有）"; } }
        internal static Rect DevRect;
        internal static float DevBagRight, DevBagBottom, DevBagTop;
        internal static bool DevAbove;
        internal static bool DevOverTrash;


        internal static void Refresh(string why)
        {
            if (!Wanted) { Remove(); return; }
            Place(why);
            int t = ++_token;
            ModHelper.Delay(NightRunMod.Id, 0.1f, () => { if (t == _token) ProbeLog.Try("关闭按钮再量", () => { if (Wanted) Place(why + "，0.1 秒后再量"); else Remove(); }); });
            ModHelper.Delay(NightRunMod.Id, 0.6f, () => { if (t == _token) ProbeLog.Try("关闭按钮再量", () => { if (Wanted) Place(why + "，0.6 秒后再量"); else Remove(); }); });
        }


        internal static void Tick()
        {
            if (_holder == null) return;
            if (!Wanted) { Remove(); return; }

            PixelWindow bag = BagDock.Bag;
            if (bag == null || bag.rectTransform == null) return;
            Vector2 ap = bag.rectTransform.anchoredPosition;
            string sig = bag.widthPixels + "|" + bag.heightPixels + "|" + ap.x + "|" + ap.y + "|" + bag.rectTransform.lossyScale.x;
            PixelWindow trash = TrashWindow.Shown ? TrashWindow.Window : null;
            if (trash != null && trash.rectTransform != null) sig += "|" + trash.widthPixels + "|" + trash.heightPixels + "|" + trash.rectTransform.anchoredPosition + "|" + trash.rectTransform.lossyScale.x;
            if (sig == _sig) return;
            _sig = sig;
            ProbeLog.Try("关闭按钮跟着外出窗口", () => Place("外出窗口宽高或位置变了"));
        }

        private static string _sig = "";

        internal static void Remove()
        {
            _token++;
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
            _holder = null;
            _design = null;
            _btn = null;
            _sig = "";
        }

        private static void Place(string why)
        {
            PixelWindow bag = BagDock.Bag;
            RectTransform brt = bag != null ? bag.rectTransform : null;
            if (brt == null || !bag.IsVisible()) { Remove(); return; }
            if (_holder == null)
            {
                _design = Ui.Layer("nightrun_bagclose", out _holder);
                if (_design == null) return;
            }
            _holder.transform.SetAsLastSibling();


            Vector2 tl, br;
            if (!ToDesign(brt, new Vector3(0f, 0f, 0f), out tl) || !ToDesign(brt, new Vector3(bag.widthPixels, -bag.heightPixels, 0f), out br)) return;
            float bagRight = Mathf.Max(tl.x, br.x), bagBottom = Mathf.Max(tl.y, br.y), bagTop = Mathf.Min(tl.y, br.y);
            string label = Loc.T("nightrun.battle.btn_bag_close");
            float w = Mathf.Max(96f, Ui.TextW(label, 15f) + 32f);
            float x = Mathf.Round(bagRight + Gap), y = Mathf.Round(bagBottom - H);
            float limit = SideCol.SlabLeft - SideCol.Gap;
            bool above = x + w > limit;
            if (above) { x = Mathf.Round(Mathf.Min(bagRight, limit) - w); y = Mathf.Round(bagTop - Gap - H); }

            PixelWindow trash = TrashWindow.Shown ? TrashWindow.Window : null;
            RectTransform trt = trash != null ? trash.rectTransform : null;
            Vector2 ttl, tbr;
            bool overTrash = false;
            if (trt != null && ToDesign(trt, Vector3.zero, out ttl) && ToDesign(trt, new Vector3(trash.widthPixels, -trash.heightPixels, 0f), out tbr) && ttl.x > -1000f)
            {
                w = Mathf.Max(Mathf.Min(w, 96f), Mathf.Round(Mathf.Abs(tbr.x - ttl.x)));
                x = Mathf.Round(Mathf.Max(ttl.x, tbr.x) - w);
                y = Mathf.Round(Mathf.Min(ttl.y, tbr.y) - Gap - H);
                above = true;
                overTrash = true;
            }

            if (y < 0f) y = Mathf.Round(bagBottom + Gap);


            float bdL, bdT, bdR, bdB;
            if (TargetBoard.BoardRect(out bdL, out bdT, out bdR, out bdB) && x < bdR && x + w > bdL && y < bdB && y + H > bdT)
            {
                float nx = Mathf.Round(bdR + Gap);
                if (nx + w <= 1920f - 4f) x = nx;
            }
            DevOverTrash = overTrash;


            if (_btn != null && Mathf.Abs(((RectTransform)_btn.transform).sizeDelta.x - w) > 0.5f) { UnityEngine.Object.Destroy(_btn.gameObject); _btn = null; }
            if (_btn == null)
            {
                _btn = Ui.Button(_design, x, y, w, H, label, 15f, () =>
                    ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("背包关闭按钮", () => KeyBinds.Dispatch(KeyBinds.Bag, "关闭按钮")); ProbeLog.Flush(); }));
                _btn.DevName = label;
            }
            else ((RectTransform)_btn.transform).anchoredPosition = new Vector2(x, -y);
            DevRect = new Rect(x, y, w, H);
            DevBagRight = bagRight; DevBagBottom = bagBottom; DevBagTop = bagTop; DevAbove = above;
            string where = "关闭按钮 x " + x + "–" + (x + w) + "、y " + y + "–" + (y + H) + (overTrash ? "（\"销毁\"小窗口上面）" : above ? "（右边放不下，放在外出窗口右上角上面）" : "（外出窗口右边）")
                + "；外出窗口右边沿 " + Mathf.Round(bagRight) + "、顶边 " + Mathf.Round(bagTop) + "、底边 " + Mathf.Round(bagBottom) + "（设计单位）";
            if (where != _devWhere) ProbeLog.Line("[背包] " + where + "（" + why + "）");
            _devWhere = where;
        }


        private static bool ToDesign(RectTransform from, Vector3 local, out Vector2 design)
        {
            design = Vector2.zero;
            Canvas fc = from.GetComponentInParent<Canvas>();
            Camera fcam = fc != null && fc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? fc.rootCanvas.worldCamera : null;
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(fcam, from.TransformPoint(local));
            Canvas dc = _design.GetComponentInParent<Canvas>();
            Camera dcam = dc != null && dc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? dc.rootCanvas.worldCamera : null;
            Vector2 lp;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_design, sp, dcam, out lp)) return false;
            design = new Vector2(lp.x + 960f, 540f - lp.y);
            return true;
        }


        internal static bool DevCenter(out Vector2 screen)
        {
            screen = Vector2.zero;
            if (_btn == null) return false;
            var rt = (RectTransform)_btn.transform;
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            Canvas sc = rt.GetComponentInParent<Canvas>();
            Camera cam = sc != null && sc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
            screen = RectTransformUtility.WorldToScreenPoint(cam, (c[0] + c[2]) / 2f);
            return true;
        }

        internal static GameObject DevButtonObject { get { return _btn != null ? _btn.gameObject : null; } }





        internal static bool DevClick()
        {
            if (_btn == null || _btn.OnClick == null) return false;
            _btn.OnClick();
            return true;
        }
    }
}
