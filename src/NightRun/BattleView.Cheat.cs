using NightRun.Rules;
using UnityEngine;

namespace NightRun
{
    internal static partial class BattleView
    {


        private static UiButton _btnGod, _btnOneShot;


        private static void CheatTick()
        {
            Cheats.Apply(PlayScreen.Truth);
            if (!Cheats.Allowed || _view == null || DevStage.On)
            {
                if (_btnGod != null) UnityEngine.Object.Destroy(_btnGod.gameObject);
                if (_btnOneShot != null) UnityEngine.Object.Destroy(_btnOneShot.gameObject);
                _btnGod = _btnOneShot = null;
                return;
            }
            if (_btnGod == null || _btnGod.Label == null)
            {
                const float w = 104f, h = 30f, gap = 6f, pad = 6f;
                var root = (RectTransform)_view.parent;
                float x = AreaW - 2f * w - gap - pad, y = BoardY + pad;
                _btnGod = Ui.Button(root, x, y, w, h, "", 15f, () => { Cheats.God = !Cheats.God; Refresh(false); });
                _btnOneShot = Ui.Button(root, x + w + gap, y, w, h, "", 15f, () => { Cheats.OneShot = !Cheats.OneShot; Refresh(false); });
            }
            SetBtn(_btnGod, Loc.T(Cheats.God ? "nightrun.cheat.god_on" : "nightrun.cheat.god_off"), true, Cheats.God);
            SetBtn(_btnOneShot, Loc.T(Cheats.OneShot ? "nightrun.cheat.oneshot_on" : "nightrun.cheat.oneshot_off"), true, Cheats.OneShot);
        }

#if !NR_RELEASE

        internal static string DevCheatButtons()
        {
            if (_btnGod == null || _btnGod.Label == null) return "";
            return _btnGod.Label.text + "|" + _btnOneShot.Label.text;
        }


        internal static void DevCheatToggle(bool god)
        {
            if (god) Cheats.God = !Cheats.God; else Cheats.OneShot = !Cheats.OneShot;
            Refresh(false);
        }
#endif
    }
}
