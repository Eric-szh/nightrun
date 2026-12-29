using System;
using UnityEngine;

namespace NightRun
{



    internal static partial class BattleView
    {


        private const int BarRowMax = 5;
        private const float SkillAreaW = 386f;
        private const float BarRowStep = HandRowH + 8f;
        private const float SkillGroupGap = 16f;
        private const float SkillGroupPad = 4f, GroupEdge = 2f + SkillGroupPad, BarStep = BarIconW + 8f;
        private const int PermCount = 8;


        private static float _barRowY, _barPermX, _barPermRight;
        private static float _hintX;
        private static int _leaveSlots;


        private static void PlanBarRow()
        {
            _barRowY = BarY + 6f;
            _barPermX = AreaW - RowW(PermCount) - SkillGroupGap - SkillAreaW;
            _barPermRight = PermSlotX(PermCount - 1) + BarIconW;
        }


        private static float PermSlotX(int i) { return _barPermX + i * BarStep; }


        private static float LeaveSlotX(int i) { return _hintX + i * BarStep; }


        private static float HintWidth(float x) { return _barPermX - 12f - x; }


        private static void PlaceHint(int n)
        {
            if (_hintText == null) return;
            RectTransform r = _hintText.rectTransform;
            float x = LeaveSlotX(n);
            if (r.anchoredPosition.x == x) return;
            r.sizeDelta = new Vector2(HintWidth(x), r.sizeDelta.y);
            r.anchoredPosition = new Vector2(x, r.anchoredPosition.y);
        }


        private static float SkillBoxX { get { return _barPermRight + SkillGroupGap; } }


        private static float SkillBox(RectTransform root, int total)
        {
            float x0 = SkillBoxX, gw = SkillGroupW(Math.Min(total, BarRowMax)), gy = _barRowY - GroupEdge;
            _skillRight = x0 + gw; _skillStep = BarStep; _skillW = BarIconW;
            float ux = UpperBack(root, x0, gw, total, Ui.Rust);
            GroupBox(root, x0, gy, gw, HandRowH + 2f * GroupEdge, Ui.Rust, false);
            if (total > BarRowMax)
            {

                float sx = Mathf.Max(ux, x0) + 2f;
                Ui.Box(root, sx, gy, x0 + gw - 2f - sx, 2f, Ui.PanelDark);
            }
            return x0 + GroupEdge;
        }


        private static float AllyBoxX { get { return _barPermX - GroupEdge; } }


        private static float RowW(int n) { return n * BarStep - (BarStep - BarIconW); }


        private static float SkillGroupW(int n)
        {
            if (n <= 0) return 0f;
            return 2f * GroupEdge + RowW(n);
        }







        private static Vector2 BarSlot(int i, float left)
        {
            float step = BarStep;
            return i < BarRowMax ? new Vector2(left + i * step, _barRowY)
                : new Vector2(left + (2 * BarRowMax - 1 - i) * step, _barRowY - BarRowStep);
        }




        private static float UpperBack(RectTransform root, float x0, float lowerW, int n, Color edge)
        {
            if (n <= BarRowMax) return x0;
            float w = SkillGroupW(n - BarRowMax), x = x0 + lowerW - w;
            float y = _barRowY - GroupEdge - BarRowStep, h = BarRowStep + 2f;
            GroupBox(root, x, y, w, h, edge, true);
            return x;
        }


        private static void GroupBox(RectTransform root, float x, float y, float w, float h, Color edge, bool raycast)
        {
            Ui.Box(root, x, y, w, h, Ui.PanelDark, raycast);
            Ui.Frame(root, x, y, w, h, 2f, edge);
        }



        private const float SlotW = 100f, SlotH = 105f, SlotGap = 5f, SquadEdge = 7f, SquadTitleH = 34f, SquadTitleW = 310f;


        private static Rect? SquadRect()
        {
            if (!SquadOn) return null;
            float w = Mathf.Max(SquadTitleW, _squad.Count * SlotW + (_squad.Count - 1) * SlotGap), h = SlotH + SlotGap + SquadTitleH;
            return new Rect(SquadEdge, BoardY + AreaH - SquadEdge - h, w, h);
        }


        private static Vector2 SquadSlot(Rect bar, int i) { return new Vector2(SquadEdge + i * (SlotW + SlotGap), bar.yMax - SlotH); }
    }
}
