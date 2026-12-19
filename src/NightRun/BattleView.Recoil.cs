using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRun
{
    internal static partial class BattleView
    {




        private const float RecoilBarW = 130f, RecoilBarH = 13f;
        private const float RecoilBarFull = 50f;
        private static readonly bool[] _recoilAim = new bool[2];
        private static readonly string[] _recoilText = new string[2];


        private static void DrawRecoilBar(int h)
        {
            _recoilText[h] = null;
            RecoilPreview r = _b.PreviewRecoil(h);
            if (!r.Has) return;
            UiButton block = _btnHand[h];
            float width = _handW - HandWordW - 8f;
            RectTransform row = _kickRow[h] = Ui.Rect(block.transform, "kick", HandWordW, HandRowH, width, KickRowH);
            string word = Loc.T("nightrun.battle.kick_word");
            TextMeshProUGUI lab = Ui.Text(row, 0f, 0f, width, KickRowH - 2f, KickWordSize, TextAlignmentOptions.Left, block.Label.color, word);
            lab.enableWordWrapping = false;
            float left = Mathf.Ceil(lab.GetPreferredValues(word, 1000f, 0f).x) + 8f;

            bool aim = _recoilAim[h] && r.After >= 0;
            string text = r.Now > 0 ? "-" + r.Now + "%" : "0%";
            if (aim) text = Loc.T("nightrun.battle.recoil_next", text, r.After > 0 ? "-" + r.After + "%" : "0%");
            _recoilText[h] = text;
            TextMeshProUGUI num = Ui.Text(row, 0f, 0f, width, KickRowH - 2f, KickWordSize, TextAlignmentOptions.Left, block.Label.color, text);
            num.enableWordWrapping = false;

            float numW = Mathf.Ceil(num.GetPreferredValues(Loc.T("nightrun.battle.recoil_next", "-99%", "-99%"), 1000f, 0f).x);
            float bar = Mathf.Min(RecoilBarW, width - left - 6f - numW);
            num.rectTransform.anchoredPosition = new Vector2(left + bar + 6f, 0f);

            float y = Mathf.Round((KickRowH - 2f - RecoilBarH) / 2f);
            Ui.Box(row, left, y, bar, RecoilBarH, KickBack);
            if (aim) RecoilFill(row, left, y, bar, r.After, KickNext);
            RecoilFill(row, left, y, bar, r.Now, KickUsed);
        }

        private static void RecoilFill(RectTransform row, float left, float y, float bar, int points, Color color)
        {
            if (points <= 0) return;
            float w = Mathf.Max(2f, Mathf.Round((bar - 4f) * Mathf.Min(1f, points / RecoilBarFull)));
            Ui.Box(row, left + 2f, y + 2f, w, RecoilBarH - 4f, color);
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
