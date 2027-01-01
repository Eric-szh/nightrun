using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal static partial class BattleView
    {
        private const float Win = 6f;
        private const float Edge = 8f;
        private const float PlatePad = 6f;
        private const float BarStep = BarIconW + 8f;
        private const float BarRowStep = HandRowH + 8f;
        private const float SkillGap = 16f + PlatePad;
        private const int PermCount = 5;
        private const float EndW = 68f, ColGap = 5f;
        private const float LeftSquadGap = 15f;
        private const float TopY = Edge - Win, TopH = 69f, TaskMinW = 505f;
        private const float SlotW = 100f, SlotH = 105f, SlotGap = 5f;
        private const float TipW = 380f;
        private const float Faded = 0.35f;

        private static float _barRowY;
        private static float RowY(int row) { return _barRowY - row * BarRowStep; }
        private static float EndX { get { return CanvasW - Edge - EndW; } }
        private static float UndoX { get { return EndX - ColGap - BarIconW; } }

        private static float RowW(int n) { return n * BarStep - (BarStep - BarIconW); }



        private sealed class HudBlock
        {
            internal CanvasGroup Group;
            internal bool InBar;
            internal float Right;
            internal readonly List<Rect> Plates = new List<Rect>();
        }

        private static HudBlock _hudTask, _hudLife, _hudLeft, _hudSquad, _hudMid, _hudRight;
        private static IEnumerable<HudBlock> HudBlocks() { return new[] { _hudTask, _hudLife, _hudLeft, _hudSquad, _hudMid, _hudRight, _hudFoes }; }

        private static HudBlock NewBlock(RectTransform parent, string name, bool inBar, out RectTransform root)
        {
            root = Ui.Rect(parent, name, 0f, 0f, CanvasW, CanvasH);
            return new HudBlock { Group = root.gameObject.AddComponent<CanvasGroup>(), InBar = inBar };
        }


        private static void Plate(HudBlock block, RectTransform parent, Rect r, Color back, Color? edge)
        {
            Ui.Box(parent, r.x, r.y, r.width, r.height, back, true);
            if (edge.HasValue) Ui.Frame(parent, r.x, r.y, r.width, r.height, 2f, edge.Value);
            block.Plates.Add(r);
        }


        private static IEnumerable<Rect> ShownPlates(HudBlock block)
        {
            float lift = block.InBar && _bar != null ? _bar.Lift : 0f;
            foreach (Rect r in block.Plates) yield return new Rect(r.x + block.Right, r.y - lift, r.width, r.height);
        }


        private static IEnumerable<Rect> HudRects()
        {
            if (_forPonder) yield break;
            foreach (HudBlock block in HudBlocks()) foreach (Rect r in ShownPlates(block)) yield return r;
        }


        private static IEnumerable<Rect> HudRectsOnMap()
        {
            foreach (Rect q in HudRects()) yield return new Rect(q.x + _px, q.y + _py, q.width, q.height);
        }


        private static void SetPads()
        {
            float top = BoardY + AreaH;
            foreach (HudBlock block in new[] { _hudLeft, _hudSquad, _hudMid, _hudRight })
                foreach (Rect r in block.Plates) top = Mathf.Min(top, r.y);
            float up = TopY + TopH - BoardY, down = BoardY + AreaH - top;
            _padT = up; _padB = down;
        }

        private static float _gearShift;



        private static void ShiftPastGear()
        {
            float top = 0f, bottom = 0f;
            PixelWindow w = GearWindow.Window;
            RectTransform rt = w != null ? w.rectTransform : null;
            Vector2 a, c;
            if (rt != null && rt.gameObject.activeInHierarchy && w.IsVisible()
                && _bar.ToFrame(rt, rt.TransformPoint(Vector3.zero), out a) && _bar.ToFrame(rt, rt.TransformPoint(new Vector3(w.widthPixels, -w.heightPixels, 0f)), out c)
                && a.x < CanvasW / 2f)
            {
                float past = Mathf.Max(0f, Mathf.Round(c.x + 4f - (Edge - PlatePad)));
                if (a.y < TopY + TopH) top = past;
                if (_bar.Lift > 0f && c.y > TopOf(_hudLeft, _hudSquad) - _bar.Lift) bottom = past;
            }
            Shift(_hudTask, top);
            if (Mathf.Abs(bottom - _gearShift) < 0.5f) return;
            _gearShift = bottom;
            Shift(_hudLeft, bottom);
            Shift(_hudSquad, bottom);
            _skillSig = _allySig = null;
            Refresh(false);
        }

        private static void Shift(HudBlock block, float right)
        {
            block.Right = right;
            block.Group.GetComponent<RectTransform>().anchoredPosition = new Vector2(right, 0f);
        }



        private static int _leftCols, _rightCols;
        private static int _leftRows = 2, _rightRows = 2;


        private static Vector2 LeftExtraSlot(int k) { return new Vector2(Edge + (1 + k / _leftRows) * BarStep, RowY(_leftRows - 1 - k % _leftRows)); }


        private static Vector2 RightExtraSlot(int k) { return new Vector2(UndoX - (1 + k / _rightRows) * BarStep, RowY(_rightRows - 1 - k % _rightRows)); }

        private static float LeftRight { get { return Edge + BarIconW + _leftCols * BarStep; } }

        private static int Cols(int n, int rows) { return (n + rows - 1) / rows; }





        private static void LaySides(int nLeft, int nRight)
        {
            float free = UndoX - PlatePad - (Edge + BarIconW + (SquadOn ? LeftSquadGap + SquadW : PlatePad) + _gearShift) - (RowW(PermCount) + 2f * Edge + 2f * PlatePad);
            int max = Mathf.FloorToInt(free / BarStep);
            _leftRows = _rightRows = 2;
            while (true)
            {
                _leftCols = Cols(nLeft, _leftRows);
                _rightCols = Cols(nRight, _rightRows);
                if (_leftCols + _rightCols <= max || (_leftCols <= 1 && _rightCols <= 1)) break;
                if (_leftCols >= _rightCols) _leftRows++; else _rightRows++;
            }

            Clear(_leftBack);
            _hudLeft.Plates.Clear();
            SidePlate(_hudLeft, _leftBack, Edge, BarIconW, _btnBag != null ? 2 : 1);
            for (int c = 1; c <= _leftCols; c++) SidePlate(_hudLeft, _leftBack, Edge + c * BarStep, BarIconW, _leftRows);
            Clear(_rightBack);
            _hudRight.Plates.Clear();
            SidePlate(_hudRight, _rightBack, UndoX, _lifeRight - UndoX, 2);
            for (int c = 1; c <= _rightCols; c++) SidePlate(_hudRight, _rightBack, UndoX - c * BarStep, BarIconW, _rightRows);
            if (_btnShed != null) ((RectTransform)_btnShed.transform).anchoredPosition = new Vector2(LeftExtraSlot(0).x, -LeftExtraSlot(0).y);
        }


        private static void SidePlate(HudBlock block, RectTransform parent, float x, float w, int rows)
        {
            Plate(block, parent, new Rect(x - PlatePad, RowY(rows - 1) - PlatePad, w + 2f * PlatePad, (rows - 1) * BarRowStep + HandRowH + 2f * PlatePad), Ui.PanelDark, null);
        }


        private static float TopOf(params HudBlock[] blocks)
        {
            float top = RowY(0) - PlatePad;
            foreach (HudBlock block in blocks) foreach (Rect r in block.Plates) top = Mathf.Min(top, r.y);
            return top;
        }


        private static void DrawSides(List<ActSlot> slots)
        {
            List<ActSlot> left = slots.FindAll(s => s.Place == ActPlace.Left), right = slots.FindAll(s => s.Place == ActPlace.Right);
            ForgetSlotButtons(_leftSkillRoot);
            ForgetSlotButtons(_rightSkillRoot);
            Clear(_leftSkillRoot);
            Clear(_rightSkillRoot);
            int shed = _btnShed != null ? 1 : 0;
            LaySides(shed + left.Count, right.Count);
            for (int i = 0; i < left.Count; i++) AddSlotButton(_leftSkillRoot, LeftExtraSlot(shed + i), BarIconW, left[i]);
            for (int i = 0; i < right.Count; i++) AddSlotButton(_rightSkillRoot, RightExtraSlot(i), BarIconW, right[i]);
        }




        private static void MidBounds(out float left, out float right)
        {
            Rect? squad = SquadRect();
            left = (squad.HasValue ? squad.Value.xMax : LeftRight + PlatePad) + _gearShift;
            right = UndoX - PlatePad - _rightCols * BarStep;
        }


        private static Vector2 GroupSlot(int i, float x, int per, int firstRow) { return new Vector2(x + (i % per) * BarStep, RowY(firstRow + i / per)); }


        private static void GroupPlates(RectTransform parent, float x, int n, int per, int firstRow, Color? edge)
        {
            for (int row = 0; row * per < n; row++)
            {
                float w = RowW(Math.Min(per, n - row * per)), y = RowY(firstRow + row);
                Plate(_hudMid, parent, new Rect(x - PlatePad, y - PlatePad, w + 2f * PlatePad, HandRowH + 2f * PlatePad), Ui.PanelDark, edge);
                if (edge.HasValue && row > 0) Ui.Box(parent, x - 4f, y + HandRowH + 2f, w + 8f, 4f, Ui.PanelDark);
            }
        }





        private static Func<int, Vector2> DrawHeroMid(RectTransform parent, int n, out float permX)
        {
            float left, right;
            MidBounds(out left, out right);
            _hudMid.Plates.Clear();
            int fit = Mathf.FloorToInt((right - left - 2f * Edge - 2f * PlatePad - RowW(PermCount) - SkillGap + BarStep - BarIconW) / BarStep);
            bool above = n > 0 && fit < Math.Min(n, 5);
            int per = above ? 5 : Math.Max(1, Math.Min(n, fit)), firstRow = above ? 1 : 0;
            float skillW = n > 0 ? RowW(Math.Min(n, per)) : 0f;
            float w = RowW(PermCount) + (n > 0 && !above ? SkillGap + skillW : 0f);
            permX = Mathf.Round((left + right - w) / 2f);
            float x = above ? Mathf.Round((left + right - skillW) / 2f) : permX + RowW(PermCount) + SkillGap;
            Plate(_hudMid, parent, new Rect(permX - PlatePad, RowY(0) - PlatePad, RowW(PermCount) + 2f * PlatePad, HandRowH + 2f * PlatePad), Ui.PanelDark, null);
            GroupPlates(parent, x, n, per, firstRow, Ui.Rust);
            _skillLeft = x - PlatePad; _skillRight = x + skillW + PlatePad; _skillAbove = above; _skillStep = BarStep; _skillW = BarIconW;
            return i => GroupSlot(i, x, per, firstRow);
        }


        private static Func<int, Vector2> DrawAllyMid(RectTransform parent, int n)
        {
            float left, right;
            MidBounds(out left, out right);
            _hudMid.Plates.Clear();
            int fit = Mathf.FloorToInt((right - left - 2f * Edge - 2f * PlatePad + BarStep - BarIconW) / BarStep);
            int per = Math.Max(1, Math.Min(n, fit));
            float x = Mathf.Round((left + right - RowW(per)) / 2f);
            GroupPlates(parent, x, n, per, 0, null);
            return i => GroupSlot(i, x, per, 0);
        }




        private static Rect? SquadRect()
        {
            if (!SquadOn) return null;
            return new Rect(LeftRight + LeftSquadGap, RowY(0) + HandRowH - SlotH, SquadW, SlotH);
        }

        private static float SquadW { get { return _squad.Count * SlotW + (_squad.Count - 1) * SlotGap; } }


        private static Vector2 SquadSlot(Rect bar, int i) { return new Vector2(bar.x + i * (SlotW + SlotGap), bar.y); }



        private static RectTransform _taskBack, _lifeBack;
        private static float _lifeBarsX, _lifeRight;
        private static float _lifeLeft;
        private static string _lifeSig;


        private static void DrawTaskBox(bool alert, float w)
        {
            Clear(_taskBack);
            _hudTask.Plates.Clear();
            Plate(_hudTask, _taskBack, new Rect(Edge, TopY, w, TopH), Ui.Panel, Ui.Cyan);
            RectTransform rt = _objective.rectTransform;
            rt.anchoredPosition = new Vector2(Edge + 10f, -(alert ? TopY + 33f : TopY + 2f));
            rt.sizeDelta = new Vector2(w - 20f, alert ? 34f : TopH - 4f);
        }


        private static void DrawLifeBox()
        {
            string name = SquadOn ? Name(_b.Player.Id) : "";
            if (name == _lifeSig) return;
            _lifeSig = name;
            Clear(_lifeBack);
            _hudLife.Plates.Clear();
            TextMeshProUGUI t = null;
            float nameW = 0f;
            if (name.Length > 0)
            {
                t = Ui.Text(_lifeBack, 0f, TopY, 160f, TopH, 20f, TextAlignmentOptions.Left, Ui.Ink, name);
                t.enableWordWrapping = false;
                t.enableAutoSizing = true;
                t.fontSizeMin = 12f; t.fontSizeMax = 20f;
                nameW = Mathf.Clamp(Mathf.Ceil(t.GetPreferredValues(name, 999f, TopH).x), 24f, 160f);
            }
            _lifeLeft = _lifeBarsX - 10f - (t != null ? nameW + 20f : 0f);
            Plate(_hudLife, _lifeBack, new Rect(_lifeLeft, TopY, _lifeRight - _lifeLeft, TopH), Ui.Panel, Ui.Cyan);
            if (t == null) return;
            t.rectTransform.anchoredPosition = new Vector2(_lifeLeft + 10f, -TopY);
            t.rectTransform.sizeDelta = new Vector2(nameW, TopH);
            t.transform.SetAsLastSibling();
            Ui.Box(_lifeBack, _lifeBarsX - 12f, TopY + 12f, 2f, TopH - 24f, Ui.CyanDim);
        }



        private static RectTransform _sayRoot, _btnTipRoot, _sideBtnTip;
        private static string _sayShown = "", _tipShown = "";


        private static string TipText(string tip)
        {
            int i = tip.IndexOf("）：", StringComparison.Ordinal), skip = 2;
            int en = tip.IndexOf("): ", StringComparison.Ordinal);
            if (en >= 0 && (i < 0 || en < i)) { i = en; skip = 3; }
            if (i < 0) return tip;
            return tip.Substring(0, i + 1) + "\n<color=#" + ColorUtility.ToHtmlStringRGB(Ui.Cyan) + ">" + tip.Substring(i + skip) + "</color>";
        }


        private static Rect RectIn(RectTransform layer, RectTransform rt)
        {
            var k = new Vector3[4];
            rt.GetWorldCorners(k);
            Vector3 a = layer.InverseTransformPoint(k[1]), c = layer.InverseTransformPoint(k[3]);
            return new Rect(a.x, -a.y, c.x - a.x, a.y - c.y);
        }


        private static bool DrawBtnTip()
        {
            HideBtnTip();
            UiButton at = _btnTipAt;
            if (_btnTip == null || at == null || !at.gameObject.activeInHierarchy || (_playing && at != _btnEnd)) return false;
            string tip = _btnTip();
            if (string.IsNullOrEmpty(tip)) return false;
            _tipShown = tip;
            tip = TipText(tip);
            var rt = (RectTransform)at.transform;

            Transform menu = _ammoMenuBox != null && rt.IsChildOf(_ammoMenuBox) ? _ammoMenuBox : null;
            if (rt.IsChildOf(_menuLayer))
            {
                menu = rt;
                while (menu.parent != _menuLayer) menu = menu.parent;
            }
            if (menu == null && rt.IsChildOf(_sideBtnTip.parent))
            {

                Rect b = RectIn(_sideBtnTip, rt);
                TipBox.Show(_sideBtnTip, tip, b.x, b.y, b.width, b.height, InfoW, InfoH);
                return true;
            }
            Rect btn = RectIn(_btnTipRoot, rt);
            HudBlock block = null;
            foreach (HudBlock x in HudBlocks()) if (rt.IsChildOf(x.Group.transform)) block = x;
            float top = btn.y;
            if (menu != null)
            {

                foreach (Image i in menu.GetComponentsInChildren<Image>())
                    if (i.color.a > 0f) top = Mathf.Min(top, RectIn(_btnTipRoot, i.rectTransform).y);
            }
            else if (block != null) foreach (Rect r in ShownPlates(block)) top = Mathf.Min(top, r.y);
            Rect shown = TipBox.Show(_btnTipRoot, tip, btn.x, top, btn.width, 0f, CanvasW, CanvasH, null, true, TipW, 16f);
            if (menu != null && shown.yMax > top)
                shown = TipBox.Show(_btnTipRoot, tip, btn.x, btn.y, btn.width, btn.height, CanvasW, CanvasH, btn.x > CanvasW / 2f ? btn.x - TipW - 12f : btn.xMax + 12f, false, TipW, 16f);
            _btnTipRoot.anchoredPosition = new Vector2(Dodge(shown) - shown.x, 0f);
            return true;
        }

        private static void HideBtnTip()
        {
            _tipShown = "";
            _btnTipRoot.anchoredPosition = Vector2.zero;
            TipBox.Clear(_btnTipRoot);
            TipBox.Clear(_sideBtnTip);
        }


        private static void ShowSay(string text)
        {
            _sayShown = text ?? "";
            Clear(_sayRoot);
            _sayRoot.anchoredPosition = Vector2.zero;
            if (_sayShown.Length == 0) { DrawFoeStrip(); return; }
            const float max = 700f, size = 17f;
            TextMeshProUGUI t = Ui.Text(_sayRoot, 0f, 0f, max, 200f, size, TextAlignmentOptions.Center, Ui.Warn, _sayShown);
            t.enableWordWrapping = true;
            t.ForceMeshUpdate();
            float w = Mathf.Ceil(Mathf.Min(max, t.GetPreferredValues(_sayShown, 9999f, 0f).x)) + 24f;
            float h = Mathf.Ceil(t.GetPreferredValues(_sayShown, w - 24f, 0f).y) + 12f;
            float left, right, bottom = RowY(0) - PlatePad;
            MidBounds(out left, out right);
            foreach (Rect r in _hudMid.Plates) bottom = Mathf.Min(bottom, r.y);
            float x = Mathf.Round(Mathf.Clamp((left + right - w) / 2f, 0f, CanvasW - w)), y = bottom - 4f - h;
            Ui.Box(_sayRoot, x, y, w, h, Ui.Panel, true);
            Ui.Frame(_sayRoot, x, y, w, h, 2f, Ui.Warn);
            t.rectTransform.anchoredPosition = new Vector2(x + 12f, -(y + 6f));
            t.rectTransform.sizeDelta = new Vector2(w - 24f, h - 12f);
            t.transform.SetAsLastSibling();
            float lift = _bar != null ? _bar.Lift : 0f;
            _sayRoot.anchoredPosition = new Vector2(Dodge(new Rect(x, y - lift, w, h)) - x, 0f);
            _sayTop = y;
            DrawFoeStrip();
        }




        private static Rect UnitRect(Unit u)
        {
            Rect r = On(BodyRect(PosOf(u.Id), PeopleHead));
            r.x -= _px; r.y -= _py;
            return r;
        }


        private static float Dodge(Rect box)
        {
            var keep = new List<Rect>();
            foreach (Unit u in _b.Units) if (!u.Down && (u == _b.Player || u.Id == _targetId)) keep.Add(UnitRect(u));
            Func<float, bool> clear = x => keep.TrueForAll(k => !k.Overlaps(new Rect(x, box.y, box.width, box.height)));
            if (clear(box.x)) return box.x;
            float best = box.x, far = float.MaxValue;
            foreach (Rect k in keep)
                foreach (float x in new[] { k.xMin - box.width - 2f, k.xMax + 2f })
                    if (x >= 0f && x + box.width <= CanvasW && Mathf.Abs(x - box.x) < far && clear(x)) { best = x; far = Mathf.Abs(x - box.x); }
            return Mathf.Round(best);
        }


        private static void FadeTick()
        {
            Canvas canvas = _hudRoot.GetComponentInParent<Canvas>();
            Camera cam = WindowArea.CamOf(canvas);
            Vector2 local;
            bool over = RectTransformUtility.ScreenPointToLocalPointInRectangle(_hudRoot, Input.mousePosition, cam, out local);
            Vector2 mouse = new Vector2(local.x, -local.y);
            var units = new List<Rect>();
            foreach (Unit u in _b.Units)
            {
                if (u.Down) continue;
                units.Add(UnitRect(u));
            }
            foreach (HudBlock block in HudBlocks())
            {
                bool covered = false, hovered = false;
                foreach (Rect r in ShownPlates(block))
                {
                    if (over && r.Contains(mouse)) hovered = true;
                    foreach (Rect u in units) if (u.Overlaps(r)) { covered = true; break; }
                }
                float want = covered && !hovered ? Faded : 1f;
                if (block.Group.alpha != want) block.Group.alpha = want;
            }
        }
    }
}
