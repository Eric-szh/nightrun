using NightRun.Rules;

namespace NightRun
{
    internal static partial class BattleView
    {




        private static readonly bool[] _recoilAim = new bool[2];
        private static readonly string[] _recoilText = new string[2];


        private static void DrawRecoilBar(int h)
        {
            _recoilText[h] = null;
            RecoilPreview r = _b.PreviewRecoil(h);
            if (!r.Has) return;
            _kickRow[h] = HandBlock.RecoilRow(_btnHand[h], _handW, r, _recoilAim[h], out _recoilText[h]);
        }


        private static void AimRecoilBar(int hand)
        {
            if (hand < 0 || hand > 1 || !_b.PreviewRecoil(hand).Has) return;
            _recoilAim[hand] = true;
            DrawKickCells(hand);
        }

        private static string RecoilTip(int hand)
        {
            RecoilPreview r = _b.PreviewRecoil(hand);
            return r.Has ? Loc.T("nightrun.battle.hand_recoil_tip", r.Now > 0 ? "-" + r.Now + "%" : "0%") : null;
        }


        internal static string DevRecoilBar(int h) { return _recoilText[h] ?? "无"; }
    }
}
