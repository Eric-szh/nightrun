using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace NightRun
{





    internal static partial class BattleView
    {
        private const float KickRowH = 20f, KickCell = 14f, KickCellStep = 18f, KickWordSize = 14f;
        private static readonly Color KickUsed = new Color(0.94f, 0.69f, 0.47f), KickNext = new Color(1f, 0.93f, 0.78f), KickEmpty = new Color(0.55f, 0.60f, 0.72f), KickBack = new Color(0.12f, 0.11f, 0.16f);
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
            int cap = KickCells.Cap(_b.Cfg, g.Weapon), now = _b.KickNow(_b.Player, g), n = Mathf.Max(cap, now + add);
            float width = _handW - HandWordW - 8f;
            _kickRow[h] = Ui.Rect(block.transform, "kick", HandWordW, HandRowH, width, KickRowH);
            string word = Loc.T("nightrun.battle.kick_word");
            TextMeshProUGUI lab = Ui.Text(_kickRow[h], 0f, 0f, width, KickRowH - 2f, KickWordSize, TextAlignmentOptions.Left, block.Label.color, word);
            lab.enableWordWrapping = false;
            float left = Mathf.Ceil(lab.GetPreferredValues(word, 1000f, 0f).x) + 8f;
            float step = Mathf.Min(KickCellStep, Mathf.Floor((width - left) / n)), size = Mathf.Min(KickCell, step - 2f);
            for (int i = 0; i < n; i++)
            {
                float x = left + i * step, y = Mathf.Round((KickRowH - 2f - size) / 2f);
                Ui.Box(_kickRow[h], x, y, size, size, KickBack);
                if (i < now + add) Ui.Box(_kickRow[h], x + 2f, y + 2f, size - 4f, size - 4f, i < now ? KickUsed : i >= cap ? Ui.Bad : KickNext);
                else Ui.Frame(_kickRow[h], x + 2f, y + 2f, size - 4f, size - 4f, 2f, KickEmpty);
            }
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
                SetHandBlock(_btnHand[h], top, HandRowH + _handExtra[h] - under);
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


        private static void SetHandBlock(UiButton block, float top, float height)
        {
            MoveY(block, top);
            RectTransform rt = (RectTransform)block.transform;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
            Image[] f = block.Frame;
            if (f == null || f.Length < 4) return;
            f[1].rectTransform.anchoredPosition = new Vector2(0f, -(height - 2f));
            for (int i = 2; i < 4; i++) f[i].rectTransform.sizeDelta = new Vector2(2f, height - 4f);
        }


        private static string KickTip(int hand)
        {
            HeldItem g = GunOf(hand);
            if (g == null || !KickCells.Has(g.Weapon)) return null;
            return Loc.T(g.Weapon.Barrels > 0 ? "nightrun.battle.hand_kick_tip_barrel" : "nightrun.battle.hand_kick_tip",
                _b.KickNow(_b.Player, g), KickCells.Cap(_b.Cfg, g.Weapon), KickCells.PerShot(_b.Cfg, g.Weapon));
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
            KickPreview k = _b.PreviewKick(hand, aim, apCost);
            if (!k.Has) { AimRecoilBar(hand); return null; }
            _kickAdd[hand] = k.Add;
            DrawKickCells(hand);
            if (!k.Over) return DetailOn ? Loc.T("nightrun.battle.kick_row", k.Add, k.Now + k.Add, k.Cap) : null;
            if (k.Moves)
            {
                DashedCellFrame(k.To, 2f, Ui.Warn);
                Vector2 a = Center(_b.Player.Pos), b = Center(k.To);
                Ui.Line(_aimLayer, a.x, a.y, b.x, b.y, 2f, Ui.Warn);
            }
            return "<color=#" + ColorUtility.ToHtmlStringRGB(Ui.Warn) + ">" + Loc.T((k.NextTurn ? "nightrun.battle.kick_badge_next" : "nightrun.battle.kick_badge") + (k.Moves ? "" : "_stuck")) + "</color>";
        }


        private static string BarrelBlocked(int hand)
        {
            HeldItem g = GunOf(hand);
            string why;
            if (g == null || g.Weapon.Barrels == 0 || _b.IsOver || CanDo(BattleAction.SwitchMode(hand), out why)) return "";
            return why == "onebarrel" ? "\n" + Loc.T("nightrun.battle.mode_one_barrel")
                : why == "stamina" ? "\n" + Loc.T("nightrun.battle.need_stamina", _b.AllBarrelsStamina(hand)) : "";
        }


        private static float KickBeat(BattleEvent e)
        {
            if ((e.Amount & 1) == 0)
            {
                _visPos[e.UnitId] = e.To;
                _beatMoveId = e.UnitId; _beatMoveFrom = e.From; _beatMoveCells = 1;
                _beatMovePath = new List<Pos> { e.From, e.To };
            }
            else _beatShakeId = e.UnitId;
            Floater.Spawn(_fxLayer, Chest(e.From), Loc.T("nightrun.battle.float_kicked"), Ui.Warn, _cell);
            return 0.30f;
        }


        private static string KickLine(BattleEvent e)
        {
            string key = (e.Amount & 1) == 0 ? "nightrun.battle.log_kicked" : "nightrun.battle.log_kicked_stuck";
            if (e.UnitId != _b.Player.Id) return Loc.T(key, Name(e.UnitId));
            return Loc.T(key + ((e.Amount & 2) != 0 ? "_you_next" : "_you"));
        }
    }
}
