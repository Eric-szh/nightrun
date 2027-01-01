using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using TMPro;

namespace NightRun
{





    internal static partial class BattleView
    {
        private const float KickRowH = HandBlock.KickRowH;
        private static readonly RectTransform[] _kickRow = new RectTransform[2];
        private static readonly float[] _handExtra = new float[2];
        private static readonly int[] _kickAdd = new int[2];


        private static void DrawKickCells(int h)
        {
            int add = _kickAdd[h];
            UiButton block = _btnHand[h];
            if (block == null) return;
            if (_kickRow[h] != null) Object.Destroy(_kickRow[h].gameObject);
            _kickRow[h] = null;
            HeldItem g = GunOf(h);
            if (g == null || !KickCells.Has(g.Weapon)) { _recoilText[h] = null; if (g != null) DrawRecoilBar(h); return; }
            _recoilText[h] = null;
            _kickRow[h] = HandBlock.CellsRow(block, _handW, _b.KickCapOf(g.Weapon), _b.KickNow(_b.Player, g), add);
        }

        private static float HandTop(int h) { return HandsTop + h * (HandRowH + HandGap) + (h > 0 ? _handExtra[0] : 0f); }




        private static void LayoutHandRows()
        {
            bool moved = false;
            for (int h = 0; h < 2; h++)
            {
                HeldItem g = GunOf(h);
                float extra = (g != null && (KickCells.Has(g.Weapon) || _b.PreviewRecoil(h).Has) ? KickRowH : 0f) +(HasUnderRow(g) ? UnderRowH : 0f);
                moved |= extra != _handExtra[h];
                _handExtra[h] = extra;
            }
            for (int h = 0; h < 2; h++)
            {
                if (_btnHand[h] == null) continue;
                float top = HandTop(h);
                HeldItem g = GunOf(h);
                float under = HasUnderRow(g) ? UnderRowH : 0f;
                HandBlock.SetHeight(_btnHand[h], top, HandRowH + _handExtra[h] - under);
                MoveUnderRow(h, top + HandRowH + _handExtra[h] - under);
                MoveY(_btnHandReload[h], top);
                MoveY(_btnHandAmmo[h], top + HandBtnStep);
                MoveY(_btnHandMode[h], top);
                MoveY(_btnHandBolt[h], top);
            }
            if (!moved || _chipRoot == null) return;
            _chipRoot.anchoredPosition = new Vector2(_chipRoot.anchoredPosition.x, -ChipsTopB);
            _chipSig = null;
        }

        private static void MoveY(UiButton b, float top)
        {
            if (b == null) return;
            RectTransform rt = (RectTransform)b.transform;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -top);
        }


        private static string KickTip(int hand)
        {
            HeldItem g = GunOf(hand);
            if (g == null || !KickCells.Has(g.Weapon)) return null;
            return Loc.T(g.Weapon.Barrels > 0 ? "nightrun.battle.hand_kick_tip_barrel" : "nightrun.battle.hand_kick_tip",
                _b.KickNow(_b.Player, g), _b.KickCapOf(g.Weapon), _b.KickPerShotOf(g.Weapon));
        }


        internal static string DevHandRows
        {
            get
            {
                if (_btnHand[0] == null || _btnHand[1] == null || _logBox == null) return "";
                return "手块高 " + ((RectTransform)_btnHand[0].transform).sizeDelta.y + " " + ((RectTransform)_btnHand[1].transform).sizeDelta.y
                     + "，两只手底 " + HandsBottom + "，记录顶 " + Mathf.Round(-_logBox.rectTransform.anchoredPosition.y);
            }
        }


        private static string DrawKickPreview(int hand, Pos aim, int apCost = -1)
        {
            return DrawKick(hand, _b.PreviewKick(hand, aim, apCost), _b.Player.Pos);
        }


        private static string DrawKick(int hand, KickPreview k, Pos from)
        {
            if (!k.Has) { AimRecoilBar(hand); return null; }
            _kickAdd[hand] = k.Add;
            DrawKickCells(hand);
            if (!k.Over) return DetailOn ? Loc.T("nightrun.battle.kick_row", k.Add, k.Now + k.Add, k.Cap) : null;
            if (k.Moves)
            {
                DashedCellFrame(k.To, 2f, Ui.Warn);
                Vector2 a = Center(from), b = Center(k.To);
                Ui.Line(_aimLayer, a.x, a.y, b.x, b.y, 2f, Ui.Warn);
            }
            return "<color=#" + ColorUtility.ToHtmlStringRGB(Ui.Warn) + ">" + Shown.Fixed(Loc.T((k.NextTurn ? "nightrun.battle.kick_badge_next" : "nightrun.battle.kick_badge") + (k.Moves ? "" : "_stuck"))) + "</color>";
        }


        private static string BarrelBlocked(int hand)
        {
            HeldItem g = GunOf(hand);
            if (g == null || g.Weapon.Barrels == 0 || _b.IsOver) return "";
            ActionQuote q = PlayScreen.Asked.Quote(Mine(BattleAction.SwitchMode(hand)));
            if (q.Allowed) return "";
            string no = WhyText.Say(WhySay.Barrel, q.Why, q.Need);
            return no == null ? "" : "\n" + no;
        }


        private static float KickBeat(BattleEvent e)
        {
            if ((e.Amount & 1) == 0)
            {
                _beatMoveId = e.UnitId; _beatMoveFrom = e.From; _beatMoveCells = 1;
                _beatMovePath = new List<Pos> { e.From, e.To };
            }
            else _beatShakeId = e.UnitId;
            FxSay(e.From, Loc.T("nightrun.battle.float_kicked"), Ui.Warn);
            return 0.30f;
        }


        private static string KickLine(BattleEvent e)
        {
            string key = (e.Amount & 1) == 0 ? "nightrun.battle.log_kicked" : "nightrun.battle.log_kicked_stuck";
            if (e.UnitId != _b.Hero.Id) return Loc.T(key, Name(e.UnitId));
            return Loc.T(key + ((e.Amount & 2) != 0 ? "_you_next" : "_you"));
        }
    }
}
