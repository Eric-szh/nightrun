using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{






    internal static partial class BattleView
    {
        private static HpUi _meHp;
        private static ArmorUi _meAr;
        private static Image _meApFill;
        private static int _meApN;
        private static float _meHpFullW;


        private static int MeApSlots(Unit p) { return Mathf.Max(_b != null ? _b.Cfg.ActionPoints : 3, p.AP); }


        private static void DrawMeBar(RectTransform over, Unit p, HeadRow.Stack s)
        {
            _meAr = DrawArmorBar(over, p, s.Armor);
            _meHp = DrawHpBar(over, p, s.Bar);
            float k = HdK, y = s.Bar.Y + 16f * k, h = 4f * k;
            _meApN = MeApSlots(p);
            Ui.Box(over, _meHp.X, y, _meHp.Full, h, new Color(0.16f, 0.20f, 0.18f));
            _meApFill = Ui.Box(over, _meHp.X, y, _meHp.Full, h, MachineryStyle.PROGRESS_FILL);
            _meApFlash = Ui.Box(over, _meHp.X, y, _meHp.Full, h, MachineryStyle.PROGRESS_FILL_DANGER);
            _meApFlash.enabled = false;

            if (_meHp.Full / _meApN > 4f * k)
            for (int i = 1; i < _meApN; i++) Ui.Box(over, _meHp.X + _meHp.Full * i / _meApN - k, y, 2f * k, h, new Color(HdPlate.r, HdPlate.g, HdPlate.b, 1f));
            MeBarSet(p);
        }


        private static void MeBarSet(Unit p)
        {
            if (_meHp.Fill == null || _meApFill == null || p == null) return;
            HpBarSet(_meHp, p);
            _meHpFullW = _meHp.Full * p.MaxHp / Mathf.Max(1, p.MaxHp + ShownTemp(p));
            int hp = Mathf.Max(0, ShownHp(p));
            _meHp.Fill.color = hp <= 30 ? MachineryStyle.PROGRESS_FILL_DANGER : hp <= 60 ? MachineryStyle.PROGRESS_FILL_WARNING : MachineryStyle.PROGRESS_FILL;
            ArmorBarSet(_meAr, p);
            int max = _b != null ? _b.Cfg.ActionPoints : 3;
            SetW(_meApFill, _meHp.Full * Mathf.Clamp01((float)p.AP / Mathf.Max(1, _meApN)));
            _meApFill.color = p.AP > max ? MachineryStyle.PROGRESS_FILL_WARNING : MachineryStyle.PROGRESS_FILL;
        }

#if !NR_RELEASE

        internal static Rect? DevMeBarRect() { return _b != null ? DevBarRect(_b.Player) : null; }
        internal static float DevMeHpFillW { get { return _meHp.Fill != null && _meHp.Fill.enabled ? _meHp.Fill.rectTransform.sizeDelta.x : 0f; } }

        internal static float DevMeHpFullW { get { return _meHpFullW; } }
        internal static int DevMeApLit { get { return _meApFill != null && _meApFill.enabled ? Mathf.RoundToInt(_meApFill.rectTransform.sizeDelta.x / Mathf.Max(1f, _meHp.Full) * _meApN) : 0; } }
#endif
    }
}
