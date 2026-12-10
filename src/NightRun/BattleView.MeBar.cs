using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{








    internal static partial class BattleView
    {
        private const int MeApRows = 2;

        private static Image _meHpFill, _meApFill;
        private static float _meHpPx;
        private static int _meApN;


        private static int MeApSlots(Unit p) { return Mathf.Max(_b != null ? _b.Cfg.ActionPoints : 3, p.AP); }


        private static float MeBlockH(Unit p, float ap) { return (HeadBar.InnerRows + 1 + MeApRows + 2) * ap; }


        private static float MeBlockW(Unit p, float ap) { return HeadBar.Width(p.MaxHp, ap); }


        private static void DrawMeBar(RectTransform over, Unit p, float x0, float top)
        {
            float ap = HeadBar.Ap(_cell);
            Color outline = new Color(0.161f, 0.133f, 0.204f), empty = new Color(0.106f, 0.086f, 0.133f);
            int inLen = HeadBar.InnerLen(p.MaxHp);
            float inH = HeadBar.InnerRows * ap;
            _meHpPx = inLen * ap;
            _meApN = MeApSlots(p);
            Ui.Box(over, x0, top, MeBlockW(p, ap), MeBlockH(p, ap), outline);
            Ui.Box(over, x0 + ap, top + ap, _meHpPx, inH, empty);
            _meHpFill = Ui.Box(over, x0 + ap, top + ap, _meHpPx, inH, MachineryStyle.PROGRESS_FILL);

            for (int k = 1; k * HeadBar.SegAp < inLen; k++)
                Ui.Box(over, x0 + ap + (k * HeadBar.SegAp - 1) * ap, top + ap, ap, inH, new Color(0f, 0f, 0f, 0.55f));
            float ay = top + ap + inH + ap, aH = MeApRows * ap;
            Ui.Box(over, x0 + ap, ay, _meHpPx, aH, empty);
            _meApFill = Ui.Box(over, x0 + ap, ay, _meHpPx, aH, MachineryStyle.PROGRESS_FILL);
            _meApFlash = Ui.Box(over, x0 + ap, ay, _meHpPx, aH, MachineryStyle.PROGRESS_FILL_DANGER);
            _meApFlash.enabled = false;
            for (int k = 1; k < _meApN; k++)
                Ui.Box(over, x0 + ap + Mathf.Round(_meHpPx * k / _meApN / ap) * ap - ap, ay, ap, aH, outline);
            MeBarSet(p);
        }


        private static void MeBarSet(Unit p)
        {
            if (_meHpFill == null || _meApFill == null || p == null) return;
            int hp = Mathf.Max(0, ShownHp(p));
            float ap = HeadBar.Ap(_cell);

            SetW(_meHpFill, Mathf.Min(_meHpPx, hp * (float)HeadBar.SegAp / HpPerPip * ap));
            _meHpFill.color = hp <= 30 ? MachineryStyle.PROGRESS_FILL_DANGER : hp <= 60 ? MachineryStyle.PROGRESS_FILL_WARNING : MachineryStyle.PROGRESS_FILL;
            int max = _b != null ? _b.Cfg.ActionPoints : 3;
            SetW(_meApFill, _meHpPx * Mathf.Clamp01((float)p.AP / Mathf.Max(1, _meApN)));
            _meApFill.color = p.AP > max ? MachineryStyle.PROGRESS_FILL_WARNING : MachineryStyle.PROGRESS_FILL;
        }

        private static void SetW(Image img, float w)
        {
            RectTransform rt = img.rectTransform;
            rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
            img.enabled = w > 0.01f;
        }




        private static float StackStep(float ap) { return HeadBar.Height(ap) + 4f * ap; }
        private static float StackPad(float ap) { return 4f * ap; }

#if !NR_RELEASE

        internal static Rect? DevMeBarRect()
        {
            HeadRow.Box b;
            return _b != null && _barAt.TryGetValue(_b.Player.Id, out b) ? new Rect(b.X, b.Y, b.W, b.H) : (Rect?)null;
        }
        internal static float DevMeHpFillW { get { return _meHpFill != null && _meHpFill.enabled ? _meHpFill.rectTransform.sizeDelta.x : 0f; } }
        internal static float DevMeHpFullW { get { return _meHpPx; } }
        internal static int DevMeApLit { get { return _meApFill != null && _meApFill.enabled ? Mathf.RoundToInt(_meApFill.rectTransform.sizeDelta.x / Mathf.Max(1f, _meHpPx) * _meApN) : 0; } }
#endif
    }
}
