using UnityEngine;

namespace NightRun
{








    internal static class WindowArea
    {



        public static bool Of(RectTransform win, out float x0, out float y0, out float aw, out float ah)
        {
            x0 = 0f; y0 = 0f; aw = 0f; ah = 0f;
            RectTransform parent = win != null ? win.parent as RectTransform : null;
            if (parent == null) return false;
            aw = parent.rect.width; ah = parent.rect.height;
            Canvas dock = LetterboxManager.DockCanvas;
            RectTransform root = LetterboxManager.DockRoot;
            if (dock == null || root == null || parent != root) return true;
            int gw = LetterboxManager.GameAreaWidth, gh = LetterboxManager.GameAreaHeight;
            if (gw <= 0 || gh <= 0) return true;
            float s = dock.scaleFactor > 0f ? dock.scaleFactor : 1f;
            x0 = LetterboxManager.GameAreaX / s;
            y0 = -(Screen.height - (LetterboxManager.GameAreaY + gh)) / s;
            aw = gw / s; ah = gh / s;
            return true;
        }





        public static float? TopIn(RectTransform win, RectTransform other)
        {
            RectTransform parent = win != null ? win.parent as RectTransform : null;
            if (parent == null || other == null) return null;
            var corners = new Vector3[4];
            other.GetWorldCorners(corners);
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(CamOf(other), corners[1]);
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, sp, CamOf(parent), out local)) return null;
            return local.y - parent.rect.yMax;
        }





        public static Vector2? PointIn(RectTransform win, RectTransform other, Vector2 at)
        {
            RectTransform parent = win != null ? win.parent as RectTransform : null;
            if (parent == null || other == null) return null;
            Rect r = other.rect;
            Vector3 world = other.TransformPoint(new Vector3(r.xMin + at.x, r.yMax - at.y, 0f));
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(CamOf(other), world);
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, sp, CamOf(parent), out local)) return null;
            return new Vector2(local.x - parent.rect.xMin, local.y - parent.rect.yMax);
        }





        public static Rect ScreenArea()
        {
            int gw = LetterboxManager.GameAreaWidth, gh = LetterboxManager.GameAreaHeight;
            if (gw <= 0 || gh <= 0) return new Rect(0f, 0f, Screen.width, Screen.height);
            return new Rect(LetterboxManager.GameAreaX, LetterboxManager.GameAreaY, gw, gh);
        }




        public static void OfOrParent(RectTransform win, RectTransform parent, out float ax, out float ay, out float aw, out float ah)
        {
            if (Of(win, out ax, out ay, out aw, out ah)) return;
            ax = 0f; ay = 0f; aw = parent.rect.width; ah = parent.rect.height;
        }






        public static bool FitInGameArea(RectTransform win, float margin)
        {
            RectTransform parent = win != null ? win.parent as RectTransform : null;
            if (parent == null) return false;
            Rect area = ScreenArea();
            area = new Rect(area.x + margin, area.y + margin, Mathf.Max(1f, area.width - 2f * margin), Mathf.Max(1f, area.height - 2f * margin));
            Camera cam = CamOf(win);
            Rect r = ScreenRectOf(win, cam);
            if (r.width <= 0f || r.height <= 0f) return false;
            bool changed = false;
            float f = Mathf.Min(1f, Mathf.Min(area.width / r.width, area.height / r.height));
            if (f < 0.999f)
            {
                win.localScale = new Vector3(win.localScale.x * f, win.localScale.y * f, win.localScale.z);
                r = ScreenRectOf(win, cam);
                changed = true;
            }
            float dx = 0f, dy = 0f;
            if (r.xMin < area.xMin) dx = area.xMin - r.xMin; else if (r.xMax > area.xMax) dx = area.xMax - r.xMax;
            if (r.yMin < area.yMin) dy = area.yMin - r.yMin; else if (r.yMax > area.yMax) dy = area.yMax - r.yMax;
            if (Mathf.Abs(dx) < 0.5f && Mathf.Abs(dy) < 0.5f) return changed;

            Camera pc = CamOf(parent);
            Vector2 a, b;
            Vector2 s0 = new Vector2(r.center.x, r.center.y);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, s0, pc, out a)) return changed;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, s0 + new Vector2(dx, dy), pc, out b)) return changed;
            win.anchoredPosition += b - a;
            return true;
        }

        private static Rect ScreenRectOf(RectTransform rt, Camera cam)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 lo = RectTransformUtility.WorldToScreenPoint(cam, corners[0]), hi = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            return Rect.MinMaxRect(Mathf.Min(lo.x, hi.x), Mathf.Min(lo.y, hi.y), Mathf.Max(lo.x, hi.x), Mathf.Max(lo.y, hi.y));
        }

        private static Camera CamOf(Transform t)
        {
            return CamOf(t != null ? t.GetComponentInParent<Canvas>() : null);
        }


        internal static Camera CamOf(Canvas c)
        {
            Canvas r = c != null ? c.rootCanvas : null;
            return r == null || r.renderMode == RenderMode.ScreenSpaceOverlay ? null : r.worldCamera;
        }
    }
}
