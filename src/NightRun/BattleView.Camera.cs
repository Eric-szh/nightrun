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


        private static void ApplyPan()
        {
            _appliedPx = Mathf.Round(_px);
            _appliedPy = Mathf.Round(_py);
            if (_pan != null)
            {
                _pan.localScale = Vector3.one;
                _pan.anchoredPosition = new Vector2(-_appliedPx, BoardY + _appliedPy) + _shakeOff;
            }
            if (_panFree != null) _panFree.anchoredPosition = new Vector2(-_appliedPx, _appliedPy) + _shakeOff;
        }





        private static void Layout(Grid g, float cell, out float ox, out float oy, out float pxMax, out float pyMax)
        {


            float topRoom = Mathf.Max(26f, Mathf.Ceil(cell * WallLift) + 2f);
            float headRoom = Mathf.Ceil(cell * PeopleHead) + 2f;
            if (headRoom > topRoom && headRoom + g.H * cell <= AreaH) topRoom = headRoom;
            float margin = Mathf.Round(cell * 0.5f);
            if (g.W * cell <= AreaW)
            {
                ox = Mathf.Floor((AreaW - g.W * cell) / 2f);
                pxMax = 0f;
            }
            else
            {
                ox = margin;
                pxMax = g.W * cell + 2f * margin - AreaW;
            }
            if (topRoom + g.H * cell <= AreaH)
            {

                oy = BoardY + topRoom + Mathf.Floor((AreaH - topRoom - g.H * cell) / 2f);
                pyMax = 0f;
            }
            else
            {
                oy = BoardY + topRoom;
                pyMax = topRoom + g.H * cell + margin - AreaH;
            }
            if (NRD.DirectorHost.Native) NRD.HiveEdgeSpace.After(_b, g, cell, ref oy, ref pyMax, AreaH, _barLift);
        }


        private static void EnsureVisible(Pos c)
        {
            if (!NRD.DirectorHost.Native)
            {
                EnsureVisibleBase(c);
                return;
            }
            bool runBase = NRD.HiveCameraReturn.Allow(_b, c);
            if (runBase) EnsureVisibleBase(c);
            NRD.HiveFollowMoves.After(runBase, _b, c, _cell, _oy, AreaH, _barLift, _pyMax, ref _tpy);
        }

        private static void EnsureVisibleBase(Pos c)
        {
            if (!Pannable) return;
            float cx = _ox + c.X * _cell + _cell / 2f, cy = _oy + c.Y * _cell + _cell / 2f, m = _cell * 1.5f;
            float vx = cx - _tpx, vy = cy - BoardY - _tpy;
            if (vx < m || vx > AreaW - m) _tpx = Mathf.Round(Mathf.Clamp(cx - AreaW / 2f, 0f, _pxMax));
            if (vy < m || vy > AreaH - m) _tpy = Mathf.Round(Mathf.Clamp(cy - BoardY - AreaH / 2f, 0f, _pyMax));
        }


        private static void FollowEvent(BattleEvent e)
        {
            if (NRD.DirectorHost.Native && !NRD.HiveCameraFollow.Allow(_b, e)) return;
            if (!Pannable || _b == null) return;
            if (e.Type == EventType.Moved) { EnsureVisible(e.To); return; }
            if (!Animated(e.Type)) return;
            Unit u = _b.Find(e.UnitId);
            if (u != null) EnsureVisible(PosOf(u.Id));
        }









        internal static void PanTick(float dt)
        {
            if (_b == null || _holder == null || _pan == null) return;
            bool input = !RealInputBlocked && !KeyBindHelper.SuppressHotkeys;
            if (input && _bigRoom && !_playing) ZoomWheel();
            if (_zoomAnim)
            {



                if (input) ZoomPanInput(dt);
                else _dragging = false;
                ZoomTick(dt);
                return;
            }
            PanLogFlush();
            if (!Pannable || _pan == null) return;
            if (input)
            {
                float kx = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                float ky = (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f);
                if (kx != 0f || ky != 0f) PanBy(kx * PanKeySpeed * dt, ky * PanKeySpeed * dt, "方向键");
                Vector2 local;
                Canvas canvas = _view.GetComponentInParent<Canvas>();
                Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                bool inside = RectTransformUtility.ScreenPointToLocalPointInRectangle(_view, Input.mousePosition, cam, out local);
                if (Input.GetMouseButtonDown(2) && inside && RectTransformUtility.RectangleContainsScreenPoint(_view, Input.mousePosition, cam))
                {
                    _dragging = true;
                    _dragAt = local;
                }
                if (_dragging && !Input.GetMouseButton(2)) _dragging = false;
                if (_dragging && inside)
                {
                    Vector2 d = local - _dragAt;
                    _dragAt = local;
                    if (d != Vector2.zero) PanBy(-d.x, d.y, "中键");
                }
            }
            else _dragging = false;
            PanSettle(dt);
        }





        private static void ZoomPanInput(float dt)
        {
            if (_view == null) return;
            float kx = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float ky = (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f);
            Vector2 move = new Vector2(-kx * PanKeySpeed * dt, -ky * PanKeySpeed * dt);
            Vector2 local;
            Canvas canvas = _view.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            bool inside = RectTransformUtility.ScreenPointToLocalPointInRectangle(_view, Input.mousePosition, cam, out local);
            if (Input.GetMouseButtonDown(2) && inside && RectTransformUtility.RectangleContainsScreenPoint(_view, Input.mousePosition, cam))
            {
                _dragging = true;
                _dragAt = local;
            }
            if (_dragging && !Input.GetMouseButton(2)) _dragging = false;
            if (_dragging && inside)
            {
                Vector2 d = local - _dragAt;
                _dragAt = local;
                move += new Vector2(d.x, -d.y);
            }
            if (move == Vector2.zero) return;
            _zoomView += move;
            _panLogHow = _dragging ? "中键（缩放中）" : "方向键（缩放中）";
            _panLogAt = Time.unscaledTime;
        }


        internal static string DevZoomDrag(float dx, float dy)
        {
            if (!_zoomAnim) return "没在缩放";
            _zoomView += new Vector2(dx, dy);
            return "缩放锚点挪到 " + Mathf.Round(_zoomView.x) + "," + Mathf.Round(_zoomView.y);
        }


        private static void PanBy(float dx, float dy, string how)
        {
            _tpx = _px = Mathf.Clamp(_px + dx, 0f, _pxMax);
            _tpy = _py = Mathf.Clamp(_py + dy, 0f, _pyMax);
            _panLogHow = how;
            _panLogAt = Time.unscaledTime;
        }


        private static void PanSettle(float dt)
        {
            float k = 1f - Mathf.Exp(-dt * 9f);
            _px = Mathf.Abs(_tpx - _px) < 1f ? _tpx : _px + (_tpx - _px) * k;
            _py = Mathf.Abs(_tpy - _py) < 1f ? _tpy : _py + (_tpy - _py) * k;
            if (Mathf.Round(_px) != _appliedPx || Mathf.Round(_py) != _appliedPy) ApplyPan();
            PanLogFlush();
        }


        private static void PanLogFlush()
        {

            if (_panLogHow == null || _dragging || Time.unscaledTime - _panLogAt < 0.5f) return;
            _panLogAt = Time.unscaledTime;
            ProbeLog.Line("[战斗] 平移到 横 " + Mathf.Round(_px) + " 竖 " + Mathf.Round(_py) + "（" + _panLogHow + "；可平移 横 " + _pxMax + " 竖 " + _pyMax + "，格子 " + _cell + "）");
            _panLogHow = null;
        }





        internal static string DevPanBy(float dx, float dy)
        {
            if (!Pannable) return "这间房放得下，不平移";
            float bx = _pan != null ? _pan.anchoredPosition.x : 0f, by = _pan != null ? _pan.anchoredPosition.y : 0f;
            PanBy(dx, dy, "开发");
            PanSettle(0f);
            float ax = _pan != null ? _pan.anchoredPosition.x : 0f, ay = _pan != null ? _pan.anchoredPosition.y : 0f;
            return "格子 " + _cell + "，平移到 横 " + Mathf.Round(_px) + "/" + _pxMax + " 竖 " + Mathf.Round(_py) + "/" + _pyMax
                + "；画面挪了 横 " + Mathf.Round(bx - ax) + " 竖 " + Mathf.Round(ay - by);
        }


        internal static Vector2 DevPanShown { get { return _pan == null ? Vector2.zero : new Vector2(-_pan.anchoredPosition.x, _pan.anchoredPosition.y - BoardY); } }
        internal static Vector2 DevPanWant { get { return new Vector2(Mathf.Round(_px), Mathf.Round(_py)); } }


        internal static string DevPanTo(float fx, float fy)
        {
            if (!Pannable) return "这间房放得下，不平移";
            _px = _tpx = Mathf.Round(Mathf.Clamp01(fx) * _pxMax);
            _py = _tpy = Mathf.Round(Mathf.Clamp01(fy) * _pyMax);
            ApplyPan();
            return "格子 " + _cell + "，平移到 横 " + _px + "/" + _pxMax + " 竖 " + _py + "/" + _pyMax;
        }


        internal static string DevPanOn(Pos c)
        {
            if (!Pannable) return "这间房放得下，不平移";
            _px = _tpx = Mathf.Round(Mathf.Clamp(_ox + c.X * _cell + _cell / 2f - AreaW / 2f, 0f, _pxMax));
            _py = _tpy = Mathf.Round(Mathf.Clamp(_oy + c.Y * _cell + _cell / 2f - BoardY - AreaH / 2f, 0f, _pyMax));
            ApplyPan();
            return "格子 " + _cell + "，平移到 横 " + _px + "/" + _pxMax + " 竖 " + _py + "/" + _pyMax;
        }

        internal static string DevPanNote()
        {
            if (_b == null) return "没有战斗";
            return "房间 " + _b.Grid.W + "×" + _b.Grid.H + "，格子 " + _cell + (Pannable ? "，平移 横 " + Mathf.Round(_px) + "/" + _pxMax + " 竖 " + Mathf.Round(_py) + "/" + _pyMax : "，不平移");
        }




        private static float FitCell(Grid g)
        {
            if (!NRD.DirectorHost.Native) return FitCellBase(g);
            float outcome = FitCellBase(g);
            NRD.HiveOpeningScale.After(_b, _panReset, ref _zoomCell, outcome);
            return outcome;
        }

        private static float FitCellBase(Grid g)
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
            if (!RectTransformUtility.RectangleContainsScreenPoint(_view, Input.mousePosition, cam)) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_view, Input.mousePosition, cam, out local)) return;
            ZoomToward(new Vector2(local.x, -local.y), Mathf.Pow(ZoomStep, wheel));
        }






        private static bool ZoomToward(Vector2 view, float factor)
        {
            if (!_bigRoom || _b == null || _pan == null) return false;
            float from = _zoomAnim ? _zoomTarget : _cell;
            float next = Mathf.Clamp(from * factor, _cellFit, _cellZoomMax);
            if (Mathf.Abs(next - from) < 0.01f) return false;
            _zoomGrid = ZoomGridAt(view);
            _zoomView = view;
            if (!_zoomAnim)
            {
                _zoomAnim = true;
                _zoomVis = _cell;

                CloseMenu();
            }
            _zoomTarget = next;
            return true;
        }


        private static Vector2 ZoomGridAt(Vector2 view)
        {
            if (!_zoomAnim) return new Vector2((view.x + _px - _ox) / _cell, (view.y + BoardY + _py - _oy) / _cell);
            float s;
            Vector2 o = ZoomOrigin(_zoomVis, out s);
            Vector2 m = new Vector2((view.x - o.x) / s, (view.y - o.y) / s);
            return new Vector2((m.x - _ox) / _cell, (m.y - _oy) / _cell);
        }





        private static Vector2 ZoomOrigin(float c, out float s)
        {
            s = c / _cell;
            float ox, oy, pxm, pym;
            Layout(_b.Grid, c, out ox, out oy, out pxm, out pym);
            float px = Mathf.Round(Mathf.Clamp(ox + _zoomGrid.x * c - _zoomView.x, 0f, pxm));
            float py = Mathf.Round(Mathf.Clamp(oy + _zoomGrid.y * c - BoardY - _zoomView.y, 0f, pym));
            return new Vector2(ox - px - _ox * s, oy - BoardY - py - _oy * s);
        }


        private static void ZoomTick(float dt)
        {
            if (!_zoomAnim || _b == null || _pan == null) return;
            float dest = Mathf.Round(_zoomTarget);
            float k = 1f - Mathf.Exp(-dt * ZoomEase);
            _zoomVis = Mathf.Abs(dest - _zoomVis) < 0.3f ? dest : _zoomVis + (dest - _zoomVis) * k;
            if (_zoomVis == dest && !_playing)
            {
                FinishZoom();
                return;
            }
            float s;
            Vector2 o = ZoomOrigin(_zoomVis, out s);
            _pan.localScale = new Vector3(s, s, 1f);
            _pan.anchoredPosition = new Vector2(o.x, -o.y);

            if (_panFree != null && _panFree.gameObject.activeSelf) _panFree.gameObject.SetActive(false);
        }


        private static void FinishZoom()
        {
            _zoomAnim = false;
            float dest = Mathf.Round(_zoomTarget);
            if (_pan != null) _pan.localScale = Vector3.one;
            if (dest == _cell)
            {
                float s;
                Vector2 o = ZoomOrigin(_cell, out s);
                _px = _tpx = -o.x;
                _py = _tpy = -o.y - BoardY;
                ApplyPan();
                if (_panFree != null) _panFree.gameObject.SetActive(true);
                return;
            }
            _zoomCell = dest;
            _zoomAnchor = true;
            CloseMenu();
            Build();
            Refresh(true);
        }


        internal static string DevZoomSmooth(Vector2 view, float factor)
        {
            if (!_bigRoom) return "这间房放得下，不缩放";
            if (_playing) FinishPlayback();
            bool ok = ZoomToward(view, factor);
            return (ok ? "开始缩放：格子 " + _cell + " → " + Mathf.Round(_zoomTarget) : "到上下限，没有缩放") + "；" + DevZoomNote();
        }


        internal static bool DevZoomAnimating { get { return _zoomAnim; } }
        internal static float DevZoomVisual { get { return _zoomAnim ? _zoomVis : _cell; } }





        private static bool ZoomAt(Vector2 view, float factor)
        {
            if (!_bigRoom || _b == null) return false;
            if (_zoomAnim)
            {

                _zoomVis = Mathf.Round(_zoomTarget);
                FinishZoom();
            }
            float next = Mathf.Clamp(Mathf.Round(_cell * factor), _cellFit, _cellZoomMax);
            if (next == _cell) return false;
            _zoomGrid = new Vector2((view.x + _px - _ox) / _cell, (view.y + BoardY + _py - _oy) / _cell);
            _zoomView = view;
            _zoomAnchor = true;
            _zoomCell = next;
            _dragging = false;
            CloseMenu();
            Build();
            Refresh(true);
            return true;
        }


        internal static Vector2 DevCellView(Pos c)
        {
            return new Vector2(_ox + c.X * _cell + _cell / 2f - _px, _oy + c.Y * _cell + _cell / 2f - BoardY - _py);
        }


        internal static Pos DevCellAt(Vector2 view)
        {
            return new Pos(Mathf.FloorToInt((view.x + _px - _ox) / _cell), Mathf.FloorToInt((view.y + BoardY + _py - _oy) / _cell));
        }


        internal static string DevZoom(Vector2 view, float factor)
        {
            if (!_bigRoom) return "这间房放得下，不缩放";
            if (_playing) FinishPlayback();
            ZoomAt(view, factor);
            return DevZoomNote();
        }

        internal static float DevCell { get { return _cell; } }
        internal static float DevCellMin { get { return _cellFit; } }
        internal static float DevCellMax { get { return _cellZoomMax; } }

        internal static string DevZoomNote()
        {
            if (_b == null) return "没有战斗";
            if (!_bigRoom) return "房间 " + _b.Grid.W + "×" + _b.Grid.H + "，格子 " + _cell + "，不缩放";
            return "格子 " + _cell + "（默认 " + MinCell + "，缩放 " + _cellFit + " 到 " + _cellZoomMax + "，倍数 " + (_cell / MinCell).ToString("0.00") + "）；"
                + (Pannable ? "平移 横 " + Mathf.Round(_px) + "/" + _pxMax + " 竖 " + Mathf.Round(_py) + "/" + _pyMax : "整间房放得下，不平移");
        }

        private static Pos PosOf(int id)
        {
            Pos p;
            if (_playing && _visPos.TryGetValue(id, out p)) return p;
            Unit u = _b.Find(id);
            return u != null ? u.Pos : new Pos(0, 0);
        }
    }
}
