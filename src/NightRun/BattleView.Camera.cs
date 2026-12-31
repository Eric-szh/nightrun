using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using EventType = NightRun.Rules.EventType;

namespace NightRun
{
    internal static partial class BattleView
    {






        private static float _scale = 1f;
        private static float OnCell { get { return _cell * _scale; } }
        private static float On(float v) { return v * _scale; }
        private static Vector2 On(Vector2 v) { return v * _scale; }
        private static Rect On(Rect r) { return new Rect(r.x * _scale, r.y * _scale, r.width * _scale, r.height * _scale); }

        private static Rect MapShown() { return new Rect(_px / _scale, (BoardY + _py) / _scale, AreaW / _scale, (BarY - BoardY) / _scale); }

        private static Vector2 MapAt(Vector2 view) { return new Vector2((view.x + _px) / _scale, (view.y + BoardY + _py) / _scale); }

        private const float ZoomStep = 1.15f;
        private const float MinScale = 0.6f;
        private const float MaxOnCell = 200f;
        private const float ZoomEase = 14f;
        private const float ClickSlop = 6f;
        private static float MaxScale { get { return Mathf.Max(1f, MaxOnCell / _cell); } }


        private static Vector2 ClampCam(Vector2 p, float s)
        {
            Grid g = _b.Grid;
            float hx = AreaW / 2f, hy = BoardY + AreaH / 2f;
            p.x = Mathf.Clamp(p.x, Mathf.Min(0f, _ox * s - hx), Mathf.Max(0f, (_ox + g.W * _cell) * s - hx));
            p.y = Mathf.Clamp(p.y, Mathf.Min(0f, _oy * s - hy), Mathf.Max(0f, (_oy + g.H * _cell) * s - hy));
            return p;
        }


        private static bool RoomShown()
        {
            Grid g = _b.Grid;
            return On(_ox) - _px >= -1f && On(_ox + g.W * _cell) - _px <= AreaW + 1f
                && On(_oy) - _py >= BoardY - 1f && On(_oy + g.H * _cell) - _py <= BoardY + AreaH + 1f;
        }



        private static void ApplyPan()
        {
            _appliedPx = Mathf.Round(_px);
            _appliedPy = Mathf.Round(_py);
            if (_pan != null)
            {
                _pan.localScale = new Vector3(_scale, _scale, 1f);
                ScaleHeads();
            }
            PlaceLayers();
            ClipFloaters();
        }


        private static void ClipFloaters()
        {
            Rect shown = MapShown();
            Floater.Clip = new Rect(shown.x + 2f, shown.y + 2f, shown.width - 4f, Mathf.Max(10f, shown.height - 4f));
        }


        private static void PlaceLayers()
        {
            Vector2 at = new Vector2(-_appliedPx, BoardY + _appliedPy) + _shakeOff;
            if (_pan != null) _pan.anchoredPosition = at;
            if (_boxLayer != null) _boxLayer.anchoredPosition = at;
            if (_panFree != null) _panFree.anchoredPosition = new Vector2(-_appliedPx, _appliedPy) + _shakeOff;
        }




        private static void Layout(Grid g, float cell, out float ox, out float oy)
        {

            float topRoom = Mathf.Max(26f, Mathf.Ceil(cell * WallLift) + 2f);
            float headRoom = Mathf.Ceil(cell * PeopleHead) + 2f;
            if (headRoom > topRoom && headRoom + g.H * cell <= AreaH) topRoom = headRoom;
            ox = Mathf.Floor((AreaW - g.W * cell) / 2f);

            oy = BoardY + topRoom + Mathf.Floor((AreaH - topRoom - g.H * cell) / 2f);
        }





        private static void EnsureVisible(Pos c, Pos? also = null)
        {

            if (RoomShown() || _userMoved) return;
            float cell = OnCell, m = cell * 1.5f, top = Mathf.Max(m, _padT), bottom = Mathf.Max(m, _padB);
            Pos o = also ?? c;
            if (Mathf.Abs(o.X - c.X) * cell > AreaW - 2f * m || Mathf.Abs(o.Y - c.Y) * cell > AreaH - top - bottom) o = c;
            float x0 = On(_ox) + Mathf.Min(c.X, o.X) * cell + cell / 2f, x1 = On(_ox) + Mathf.Max(c.X, o.X) * cell + cell / 2f;
            float y0 = On(_oy) + Mathf.Min(c.Y, o.Y) * cell + cell / 2f, y1 = On(_oy) + Mathf.Max(c.Y, o.Y) * cell + cell / 2f;
            Vector2 to = new Vector2(_tpx, _tpy);
            if (x0 - _tpx < m || x1 - _tpx > AreaW - m) to.x = (x0 + x1) / 2f - AreaW / 2f;
            if (y0 - BoardY - _tpy < top || y1 - BoardY - _tpy > AreaH - bottom) to.y = (y0 + y1) / 2f - BoardY - (top + AreaH - bottom) / 2f;
            to = ClampCam(to, _scale);
            _tpx = Mathf.Round(to.x);
            _tpy = Mathf.Round(to.y);
        }

        private static int _lookedPick = -1, _lookedActor = -1;


        private static void FollowPick()
        {
            if (_playing && OthersTurn) return;
            if (_pendTargetId == _lookedPick && _b.Player.Id == _lookedActor) return;
            bool picked = _pendTargetId >= 0 && _pendTargetId != _lookedPick, switched = _b.Player.Id != _lookedActor;
            _lookedPick = _pendTargetId;
            _lookedActor = _b.Player.Id;
            if (picked || switched) EnsureVisible(_b.Player.Pos, _pendTargetId >= 0 ? PosOf(_pendTargetId) : (Pos?)null);
        }


        private static void FollowEvent(BattleEvent e)
        {
            if (_b == null || _strike != null) return;
            if (OthersTurn) { MarkEdge(e); return; }
            if (e.Type == EventType.Moved) { if (_runAt < 0) EnsureVisible(e.To); return; }
            if (!ShownOrder.Animated(e.Type)) return;
            Unit u = _b.Find(e.UnitId);
            if (u != null) EnsureVisible(PosOf(u.Id));
        }






        internal static void PanTick(float dt)
        {
            if (_b == null || _holder == null || _pan == null) return;
            SquadTick();
            ScenesTick();
            if (_strike != null) return;
            if (!_playing) _userMoved = false;
            FollowPick();
            FadeTick();
            EdgeTick();
            Vector2 by = Vector2.zero;
            string how = "";
            if (!RealInputBlocked && !KeyBindHelper.SuppressHotkeys)
            {
                ZoomWheel();
                bool click;
                by = PanInput(dt, out how, out click);
                if (click) Home();
            }
            else _dragging = false;
            _camMoved = _zoomAnim || by != Vector2.zero;
            if (_camMoved) _camWorst = Mathf.Max(_camWorst, dt * 1000f);
            _camMoved = false;
            if (_pushT >= 0f) return;
            if (_zoomAnim)
            {

                if (by != Vector2.zero)
                {
                    if (_homing) { _homing = false; _zoomTarget = _scale; _zoomView = new Vector2(AreaW / 2f, AreaH / 2f); _zoomGrid = MapAt(_zoomView); }
                    _zoomView -= by;
                    Moved(how + "（缩放中）");
                }
                ZoomTick(dt);
                return;
            }
            if (by != Vector2.zero) PanBy(by.x, by.y, how);
            PanSettle(dt);
        }


        private static Vector2 PanInput(float dt, out string how, out bool click)
        {
            click = false;
            float kx = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float ky = (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f);
            Vector2 by = new Vector2(kx * PanKeySpeed * dt, ky * PanKeySpeed * dt), local;
            Canvas canvas = _view.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            bool inside = RectTransformUtility.ScreenPointToLocalPointInRectangle(_window, Input.mousePosition, cam, out local);
            if (Input.GetMouseButtonDown(2) && inside && RectTransformUtility.RectangleContainsScreenPoint(_window, Input.mousePosition, cam))
            {
                _dragging = true;
                _still = true;
                _dragAt = _downAt = local;
            }
            if (_dragging && (local - _downAt).magnitude > ClickSlop) _still = false;
            if (_dragging && !Input.GetMouseButton(2))
            {
                _dragging = false;
                click = _still;
            }
            if (_dragging && inside && !_still)
            {
                Vector2 d = local - _dragAt;
                _dragAt = local;
                by += new Vector2(-d.x, d.y);
            }
            how = _dragging ? "中键" : "方向键";
            return by;
        }


        private static void Moved(string how)
        {
            _userMoved = true;
            _panLogHow = how;
            _panLogAt = Time.unscaledTime;
        }


        private static void PanBy(float dx, float dy, string how)
        {
            DropPush(true);
            Vector2 p = ClampCam(new Vector2(_px + dx, _py + dy), _scale);
            _tpx = _px = p.x;
            _tpy = _py = p.y;
            Moved(how);
        }


        private static void PanSettle(float dt)
        {
            float k = 1f - Mathf.Exp(-dt * 9f);
            _px = Mathf.Abs(_tpx - _px) < 1f ? _tpx : _px + (_tpx - _px) * k;
            _py = Mathf.Abs(_tpy - _py) < 1f ? _tpy : _py + (_tpy - _py) * k;
            if (Mathf.Round(_px) != _appliedPx || Mathf.Round(_py) != _appliedPy) ApplyPan();
            PanLogFlush();
        }

        private static float _camWorst;
        private static bool _camMoved;


        private static void PanLogFlush()
        {

            if (_panLogHow == null || _dragging || Time.unscaledTime - _panLogAt < 0.5f) return;
            _panLogAt = Time.unscaledTime;
            ProbeLog.Line("[战斗] 镜头到 横 " + Mathf.Round(_px) + " 竖 " + Mathf.Round(_py) + "，倍数 " + _scale.ToString("0.00") + "（" + _panLogHow + "；进房格子 " + _cell + "），这一下最长一帧 " + _camWorst.ToString("0.0") + " 毫秒");
            _camWorst = 0f;
            _panLogHow = null;
        }




        private static float FitCell(Grid g)
        {
            float c = Mathf.Floor(Mathf.Min(MaxCell, Mathf.Min(AreaW / g.W, (AreaH - 2f) / (g.H + WallLift))));
            while (c > 8f && (g.W * c > AreaW || Mathf.Max(26f, Mathf.Ceil(c * WallLift) + 2f) + g.H * c > AreaH)) c--;
            return c;
        }


        private static void ZoomWheel()
        {
            float wheel = Input.mouseScrollDelta.y;
            if (wheel == 0f || _view == null) return;
            Canvas canvas = _view.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (!RectTransformUtility.RectangleContainsScreenPoint(_window, Input.mousePosition, cam)) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_view, Input.mousePosition, cam, out local)) return;
            ZoomToward(new Vector2(local.x, -local.y), Mathf.Pow(ZoomStep, wheel));
        }





        private static bool ZoomToward(Vector2 view, float factor)
        {
            if (_b == null || _pan == null) return false;
            DropPush(true);
            float from = _zoomAnim ? _zoomTarget : _scale;
            float next = Mathf.Clamp(from * factor, MinScale, MaxScale);
            if (Mathf.Abs(next - from) < 0.001f) return false;
            _zoomGrid = MapAt(view);
            _zoomView = view;
            _homing = false;
            StartZoom();
            _zoomTarget = next;
            Moved("滚轮");
            return true;
        }


        private static void Home()
        {
            DropPush(true);
            if (!_zoomAnim && _scale == 1f && _px == 0f && _py == 0f) return;
            StartZoom();
            _homing = true;
            _zoomTarget = 1f;
            Moved("按一下中键");
        }


        private static void StartZoom()
        {
            if (_zoomAnim) return;
            _zoomAnim = true;
            _cardsWere = AllCardsOn;
            CloseMenu();
            DropAllCards();
            ShowBoxes(false);
        }


        private static void ShowBoxes(bool shown)
        {
            foreach (RectTransform layer in new[] { _panFree, _boxLayer })
            {
                if (layer != null) Show(layer, shown).blocksRaycasts = shown;
            }
        }


        private static void SettleZoom()
        {
            while (_zoomAnim) ZoomTick(10f);
        }


        private static void ZoomTick(float dt)
        {
            if (!_zoomAnim || _b == null || _pan == null) return;
            float k = 1f - Mathf.Exp(-dt * ZoomEase);
            _scale = Mathf.Abs(_zoomTarget - _scale) < 0.002f ? _zoomTarget : _scale + (_zoomTarget - _scale) * k;
            Vector2 p = _homing
                ? new Vector2(Mathf.Abs(_px) < 1f ? 0f : _px * (1f - k), Mathf.Abs(_py) < 1f ? 0f : _py * (1f - k))
                : ClampCam(_zoomGrid * _scale - _zoomView - new Vector2(0f, BoardY), _scale);
            _px = _tpx = p.x;
            _py = _tpy = p.y;
            ApplyPan();
            if (_scale == _zoomTarget && (!_homing || p == Vector2.zero)) FinishZoom();
        }

        private static void FinishZoom()
        {
            _zoomAnim = false;
            _homing = false;
            ShowBoxes(true);
            if (_introHasCard && _introCardBox != null) { Clear(_introCardBox); IntroBuildCard(); IntroScaleCard(1f); }
            Rebox();
            if (!_playing && !_b.IsOver && _cardsWere) ShowAllCards(true);
        }



        private const float PushZoom = 0.1f, PushIn = LastFallFor, PushStay = 1.05f, PushOut = 0.45f;
        private static float _pushT = -1f, _pushFrom;
        private static Vector2 _pushHome, _pushGrid, _pushView;


        private static void PushTo(Pos at)
        {
            if (_strike != null) { _strike.Push(); return; }
            if (!FeelOn || _pan == null || RealInputBlocked) return;
            DropPush(false);
            SettleZoom();
            _pushT = 0f;
            _pushFrom = _scale;
            _pushHome = new Vector2(_px, _py);
            Pos me = _b.Hero.Pos;
            _pushView = new Vector2(On(_ox + (me.X + at.X) * _cell / 2f + _cell / 2f) - _px, On(_oy + (me.Y + at.Y) * _cell / 2f + _cell / 2f) - BoardY - _py);
            _pushGrid = MapAt(_pushView);
            DropAllCards();
            ShowBoxes(false);
        }

        private static void PushTick(float dt)
        {
            if (_pushT < 0f) return;
            _pushT += dt;
            if (_pushT >= PushIn + PushStay + PushOut) { DropPush(true); return; }
            float k = _pushT < PushIn ? _pushT / PushIn : _pushT < PushIn + PushStay ? 1f : 1f - (_pushT - PushIn - PushStay) / PushOut;
            k = Mathf.SmoothStep(0f, 1f, k);
            _scale = _pushFrom * (1f + PushZoom * k);
            Vector2 p = ClampCam(_pushGrid * _scale - _pushView - new Vector2(0f, BoardY), _scale);
            _px = _tpx = p.x;
            _py = _tpy = p.y;
            ApplyPan();
        }

        private static void DropPush(bool redraw)
        {
            if (_pushT < 0f) return;
            _pushT = -1f;
            _scale = _pushFrom;
            _px = _tpx = _pushHome.x;
            _py = _tpy = _pushHome.y;
            if (_pan != null) ApplyPan();
            ShowBoxes(true);
            if (!redraw) return;
            Rebox();
            if (!_playing && !_b.IsOver) EnsureVisible(_b.Hero.Pos);
        }


        private static void Rebox()
        {
            if (_boxLayer != null) Clear(_boxLayer);
            if (_tipLayer != null) Clear(_tipLayer);
            if (!_playing && !_b.IsOver) Refresh(false);
        }




        private static float HeadLimit() { return Mathf.Max(MapShown().yMin + 1f, (_py + TopY + TopH + 2f) / _scale); }

        private static readonly Dictionary<int, HeadFrame> _headFrames = new Dictionary<int, HeadFrame>();


        private static HeadFrame FrameOf(Unit u, float px, float py, HeadRow.Stack st)
        {
            var f = new HeadFrame
            {
                At = new Vector2(px + _cell * 0.5f, py + _cell * 0.88f - _cell * BodyFrac(u)),
                Top = st.Top - st.Down,
                Down = st.Down,
            };
            _headFrames[u.Id] = f;
            return f;
        }


        private static RectTransform HeadNode(RectTransform parent, HeadFrame f)
        {
            RectTransform r = Ui.Rect(parent, "head", 0f, 0f, CanvasW, CanvasH);
            HeadScale h = r.gameObject.AddComponent<HeadScale>();
            h.Frame = f;
            SizeHead(h);
            return r;
        }


        private static float HeadK { get { return _scale < 1f ? 1f / Mathf.Sqrt(_scale) : 1f; } }





        private static Vector2 HeadPut(HeadFrame f, Vector2 p)
        {
            float k = HeadK, limit = HeadLimit();
            float push = f.At.y + _cell < limit ? 0f : Mathf.Max(0f, limit - (f.At.y + (f.Top - f.At.y) * k));
            return f.At + (p - f.At) * k + new Vector2(0f, push - f.Down * k);
        }

        private static Rect HeadPut(int id, Rect r)
        {
            Vector2 p = HeadPut(_headFrames[id], new Vector2(r.x, r.y));
            return new Rect(p.x, p.y, r.width * HeadK, r.height * HeadK);
        }

        private static void SizeHead(HeadScale h)
        {
            Vector2 o = HeadPut(h.Frame, Vector2.zero);
            var rt = (RectTransform)h.transform;
            rt.localScale = new Vector3(HeadK, HeadK, 1f);
            rt.anchoredPosition = new Vector2(o.x, -o.y);
        }


        internal static Vector2 HeadAnchor(StatusIcon icon)
        {
            return HeadPut(icon.GetComponentInParent<HeadScale>().Frame, new Vector2(icon.TipX, icon.TipY));
        }

        private static void ScaleHeads()
        {
            foreach (HeadScale h in _pan.GetComponentsInChildren<HeadScale>(true)) SizeHead(h);
        }







        internal static string DevPanBy(float dx, float dy)
        {
            if (_b == null || _pan == null) return "没有战斗";
            float bx = _pan.anchoredPosition.x, by = _pan.anchoredPosition.y;
            PanBy(dx, dy, "开发");
            PanSettle(0f);
            return DevPanNote() + "；画面挪了 横 " + Mathf.Round(bx - _pan.anchoredPosition.x) + " 竖 " + Mathf.Round(_pan.anchoredPosition.y - by);
        }


        internal static Vector2 DevPanShown { get { return _pan == null ? Vector2.zero : new Vector2(-_pan.anchoredPosition.x, _pan.anchoredPosition.y - BoardY); } }
        internal static Vector2 DevPanWant { get { return new Vector2(Mathf.Round(_px), Mathf.Round(_py)); } }


        internal static string DevPanTo(float fx, float fy)
        {
            if (_b == null || _pan == null) return "没有战斗";
            Vector2 lo = ClampCam(new Vector2(-1e6f, -1e6f), _scale), hi = ClampCam(new Vector2(1e6f, 1e6f), _scale);
            _px = _tpx = Mathf.Round(Mathf.Lerp(lo.x, hi.x, fx));
            _py = _tpy = Mathf.Round(Mathf.Lerp(lo.y, hi.y, fy));
            ApplyPan();
            return DevPanNote();
        }


        internal static string DevPanOn(Pos c)
        {
            if (_b == null || _pan == null) return "没有战斗";
            Vector2 p = CamOn(c);
            _px = _tpx = Mathf.Round(p.x);
            _py = _tpy = Mathf.Round(p.y);
            ApplyPan();
            return DevPanNote();
        }


        private static Vector2 CamOn(Pos c)
        {
            return ClampCam(new Vector2(_px, _py) + ViewOf(c) - new Vector2(AreaW / 2f, AreaH / 2f), _scale);
        }


        private static void DevCamHome()
        {
            if (_pan == null) return;
            DropPush(false);
            if (_zoomAnim) { _zoomAnim = _homing = false; ShowBoxes(true); }
            _scale = 1f;
            _px = _py = _tpx = _tpy = 0f;
            ApplyPan();
        }


        internal static bool DevBigRoom { get { return _b != null && !RoomShown(); } }

        internal static string DevPanNote()
        {
            if (_b == null) return "没有战斗";
            return "房间 " + _b.Grid.W + "×" + _b.Grid.H + "，格子 " + OnCell.ToString("0.#") + "（进房 " + _cell + "，倍数 " + _scale.ToString("0.00")
                + "），镜头 横 " + Mathf.Round(_px) + " 竖 " + Mathf.Round(_py);
        }


        internal static string DevZoomDrag(float dx, float dy)
        {
            if (!_zoomAnim) return "没在缩放";
            _zoomView += new Vector2(dx, dy);
            return "缩放锚点挪到 " + Mathf.Round(_zoomView.x) + "," + Mathf.Round(_zoomView.y);
        }


        internal static string DevZoomSmooth(Vector2 view, float factor)
        {
            if (_b == null) return "没有战斗";
            bool ok = ZoomToward(view, factor);
            return (ok ? "开始缩放：倍数 " + _scale.ToString("0.00") + " → " + _zoomTarget.ToString("0.00") : "到上下限，没有缩放") + "；" + DevZoomNote();
        }


        internal static bool DevZoomAnimating { get { return _zoomAnim; } }


        internal static Vector2 DevCellView(Pos c) { return ViewOf(c); }


        private static Vector2 ViewOf(Pos c)
        {
            return new Vector2(On(_ox + c.X * _cell + _cell / 2f) - _px, On(_oy + c.Y * _cell + _cell / 2f) - BoardY - _py);
        }


        internal static Pos DevCellAt(Vector2 view)
        {
            Vector2 m = MapAt(view);
            return new Pos(Mathf.FloorToInt((m.x - _ox) / _cell), Mathf.FloorToInt((m.y - _oy) / _cell));
        }


        internal static string DevZoom(Vector2 view, float factor)
        {
            if (_b == null) return "没有战斗";
            if (_playing) FinishPlayback();
            if (ZoomToward(view, factor))
            {
                _scale = _zoomTarget;
                ZoomTick(1f);
            }
            return DevZoomNote();
        }

        internal static float DevCell { get { return OnCell; } }
        internal static float DevCellMin { get { return _cell * MinScale; } }
        internal static float DevCellMax { get { return _cell * MaxScale; } }

        internal static string DevZoomNote()
        {
            if (_b == null) return "没有战斗";
            return DevPanNote() + "，格子能到 " + DevCellMin.ToString("0.#") + " 到 " + DevCellMax.ToString("0.#");
        }

        private static Pos PosOf(int id)
        {
            Unit u = _b.Find(id);
            if (u == null && PlayScreen.Truth != null) u = PlayScreen.Truth.Find(id);
            return u != null ? u.Pos : new Pos(0, 0);
        }
    }


    internal struct HeadFrame { public Vector2 At; public float Top, Down; }


    internal class HeadScale : MonoBehaviour { public HeadFrame Frame; }
}
