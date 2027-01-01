using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightRun
{






















    internal static partial class RouteMap
    {
        public const int W = 356, H = 234;




        public static bool ShowGoods;





        public static RectTransform HereRoot;
        public static Vector2 HereAt;
        private static int _hereCard = -1;

        public static Vector2 EntryAt;
        public const float EntryR = 26f;

        private const float NodeW = RouteNetDrawing.NodeW, NodeH = RouteNetDrawing.NodeH, ColX = RouteNetDrawing.ColX, ColStep = RouteNetDrawing.ColStep, RowY = RouteNetDrawing.RowY, RowStep = RouteNetDrawing.RowStep;
        private const float EndW = RouteNetDrawing.EndW;

        internal static readonly List<string> DevPoints = new List<string>();
        internal static readonly List<string> DevBands = new List<string>();

        private const float Thick = 10f, Edge = 2f, Chamfer = 18f;

        private const float RingR = 14f, RingHole = 6f, CardW = 148f, CardHead = 24f, CardBody = 34f, GoodsH = 20f, CardGap = 8f;

        private static readonly Color Outline = new Color(0.13f, 0.12f, 0.14f);
        private static readonly Color Trunk = Ui.MapLine;
        private static readonly Color Upper = new Color(0.33f, 0.60f, 0.60f);
        private static readonly Color Lower = new Color(0.78f, 0.45f, 0.28f);
        private static readonly Color Door = new Color(0.86f, 0.72f, 0.34f);
        private static readonly Color Hatch = new Color(0.60f, 0.52f, 0.76f);
        private static readonly Color Closed = new Color(0.36f, 0.34f, 0.37f);
        private static readonly Color RingOff = new Color(0.43f, 0.41f, 0.44f);

        private static readonly Color LabelBack = Ui.MapBg;
        private static readonly Color LabelBackHover = Ui.SecHead;


        private static float _sx = 2f, _sy = 2f, _ox, _oy;



        private const float MinScale = 1.6f;

        private const float EdgeWord = 34f;

        private const float ZoomMax = 1.5f, ZoomStep = 1.15f;

        private static int _zoomLogToken;

        internal static float DevForceScale;
        private static bool _fill;
        private static RectTransform _view, _panRt;
        private static float _px, _py, _pxMax, _pyMax, _vw, _vh, _mapW;
        private static Route _panRoute, _zoomRoute;
        private static int _panNode = int.MinValue;
        private static float _zoom;
        private static bool _anchorOn;
        private static Vector2 _anchorArt, _anchorView;
        private static string _devLine = "";
        private static RectTransform _devRoot;
        private static readonly Dictionary<int, KeyValuePair<Vector2, Vector2>> _devCenters = new Dictionary<int, KeyValuePair<Vector2, Vector2>>();
        private static readonly Dictionary<int, GameObject> _devHits = new Dictionary<int, GameObject>();

        internal static bool Pannable { get { return _panRt != null && (_pxMax > 0f || _pyMax > 0f); } }

        private static void ApplyPan()
        {
            _px = Mathf.Clamp(_px, 0f, _pxMax);
            _py = Mathf.Clamp(_py, 0f, _pyMax);
            if (_panRt != null) _panRt.anchoredPosition = new Vector2(-Mathf.Round(_px), Mathf.Round(_py));
        }


        internal static void PanBy(float dx, float dy)
        {
            if (!Pannable) return;
            _px -= dx; _py -= dy;
            ApplyPan();
        }


        internal static bool ZoomAt(Vector2 view, float steps)
        {
            if (!Pannable || steps == 0f) return false;
            float low = DevForceScale > 0f ? DevForceScale : MinScale;
            float next = Mathf.Clamp(_zoom * Mathf.Pow(ZoomStep, steps), low, low * ZoomMax);
            if (Mathf.Abs(next - _zoom) < 0.001f) return false;
            Vector2 content = new Vector2(view.x + _px, view.y + _py);
            _anchorArt = new Vector2((content.x - _ox) / _zoom, (content.y - _oy) / _zoom);
            _anchorView = view;
            _anchorOn = true;
            _zoom = next;

            string zoomLine = "[路线图] 滚轮缩放到 " + next.ToString("0.###") + "（下限 " + low + "，上限 " + (low * ZoomMax).ToString("0.###") + "）";
            int token = ++_zoomLogToken;
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => { if (token == _zoomLogToken) ProbeLog.Try("路线图缩放记录", () => ProbeLog.Line(zoomLine)); });
            RouteView.Redraw();
            return true;
        }


        internal static bool ScreenToView(Vector2 screen, Camera cam, out Vector2 view)
        {
            view = Vector2.zero;
            if (_view == null) return false;
            Vector2 lp;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_view, screen, cam, out lp)) return false;
            view = new Vector2(lp.x, -lp.y);
            return true;
        }


        internal static string DevLine { get { return _devLine; } }
        internal static Vector2 DevPan { get { return new Vector2(Mathf.Round(_px), Mathf.Round(_py)); } }
        internal static float DevZoom { get { return _zoom; } }


        internal static bool DevScreenOf(int id, out Vector2 screen)
        {
            screen = Vector2.zero;
            KeyValuePair<Vector2, Vector2> kv;
            if (_devRoot == null || !_devCenters.TryGetValue(id, out kv)) return false;
            Canvas sc = _devRoot.GetComponentInParent<Canvas>();
            Camera cam = WindowArea.CamOf(sc);
            screen = RectTransformUtility.WorldToScreenPoint(cam, _devRoot.TransformPoint(new Vector3(kv.Value.x, -kv.Value.y, 0f)));
            return true;
        }





        internal static string DevAspect(out bool equal, out float rx, out float ry)
        {
            equal = false; rx = ry = 0f;
            int a = -1, b = -1; float best = 0f;
            var ids = new List<int>(_devCenters.Keys);
            foreach (int i in ids)
                foreach (int j in ids)
                {
                    Vector2 d = _devCenters[i].Key - _devCenters[j].Key;
                    float m = Mathf.Min(Mathf.Abs(d.x), Mathf.Abs(d.y));
                    if (m > best) { best = m; a = i; b = j; }
                }
            if (a < 0) { equal = true; return "没有横竖都隔开的两站，量不了横竖比"; }
            Vector2 sa, sb;
            if (!DevScreenOf(a, out sa) || !DevScreenOf(b, out sb)) return "量不到站在屏幕上的位置";
            Vector2 art = _devCenters[a].Key - _devCenters[b].Key, scr = sa - sb;
            rx = Mathf.Abs(scr.x / art.x); ry = Mathf.Abs(scr.y / art.y);
            equal = Mathf.Abs(rx - ry) <= 0.03f * Mathf.Max(rx, ry);
            return "站 " + a + " 和站 " + b + "：美术像素横距 " + Mathf.Abs(art.x) + "、竖距 " + Mathf.Abs(art.y) + "，屏幕横距 " + Mathf.Round(Mathf.Abs(scr.x)) + "、竖距 " + Mathf.Round(Mathf.Abs(scr.y))
                + "，横比 " + rx.ToString("0.###") + "、竖比 " + ry.ToString("0.###") + (equal ? "，相等" : "，不等");
        }


        internal static int DevFirstHit()
        {
            foreach (KeyValuePair<int, GameObject> kv in _devHits) if (kv.Value != null) return kv.Key;
            return -1;
        }


        internal static bool DevHitNode(int id, out string line)
        {
            Vector2 s;
            GameObject want;
            if (!_devHits.TryGetValue(id, out want) || want == null || !DevScreenOf(id, out s)) { line = "站 " + id + " 不能点或量不到"; return false; }
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = s }, hits);
            GameObject top = hits.Count > 0 ? hits[0].gameObject : null;
            bool ok = top == want;
            line = "站 " + id + " 圆心在屏幕 (" + Mathf.Round(s.x) + ", " + Mathf.Round(Screen.height - s.y) + ")（左上原点），最上层 " + (top != null ? top.name + (ok ? "，是这一站的点击区" : "，不是这一站的点击区") : "什么都没有");
            return ok;
        }

        private static Vector2 Map(Vector2 art)
        {
            return new Vector2(Even(_ox + art.x * _sx), Even(_oy + art.y * _sy));
        }


        private static float Even(float v) { return Mathf.Round(v / 2f) * 2f; }

        private static Vector2 Pos(RouteNode n)
        {
            return new Vector2(ColX + n.Layer * ColStep, RowY + Mathf.Round(n.Row * RowStep));
        }


        private static Vector2 Center(RouteNode n) { Vector2 p = Pos(n); return new Vector2(p.x + NodeW / 2f, p.y + NodeH / 2f); }


        private static float HubRow(Route route)
        {
            RouteNode core = route.Core;

            return core != null ? core.Row : route.Entry >= 0 && route.Entry < route.Entries.Count ? route.Entries[route.Entry].Row : 0f;
        }


        private static Vector2 ArtOf(RouteMapDef m, int r)
        {
            RouteNetDrawing.Pt p = RouteNetDrawing.Center(m, r);
            return new Vector2(p.X, p.Y);
        }



        private static string _sig;
        private static Route _sigRoute;
        private static RulesConfig _sigCfg;
        private static float _sigZoom, _sigPx, _sigPy;


        internal static void Forget() { _sig = null; _sigRoute = null; }

        internal static RectTransform View { get { return _view; } }


        private static string Signature(float vw, float vh, float safeTop, Route route, RulesConfig cfg, Func<RouteNode, string> kindName, Action<RouteNode> onEnter)
        {
            var s = new System.Text.StringBuilder(2048);
            Action<object> add = o => s.Append(o).Append('|');
            bool gates = GateTrip.On(route);
            add(vw); add(vh); add(safeTop); add(BagDock.Reserving); add(DevForceScale); add(ShowGoods); add(NightRunMod.Dev);
            add(onEnter == null); add(RunSession.PickingEntry); add(_walking); add(_walkToken); add(_haltArt); add(_haltRoute == route);
            add(Loc.T("nightrun.route.entry")); add(Loc.T("nightrun.route.exit"));
            add(route.SiteId); add(route.MapId); add(route.Current); add(route.Entry); add(route.AtEntry); add(route.Entries.Count); add(RouteNet.HereRoom(route)); add(gates);
            if (gates) { add(GateTrip.SwipedOf(route)); add(GateTrip.CaptainOf(route)); add(GateTrip.SecurityRoomOf(route)); add(UpperSecurity.CardState(route)); }
            foreach (ChaserSquad q in GateTrip.SquadsOf(route)) { add(q.Id); add(q.Delay); add(q.Fight); add(q.At); add(q.Fast); add(q.Men.Count); }
            HashSet<int> reach = Reachable(route);

            var dropped = new List<int>(_noScoutLine);
            _noScoutLine.Clear();
            foreach (RouteNode n in route.Nodes)
            {
                add(n.Id); add(n.Absent);
                if (n.Absent) continue;
                add(n.Layer); add(n.Row); add(n.Kind); add(n.ShownKind); add(n.Danger); add(n.Side); add(n.Theme); add(n.Done); add(n.Entered); add(n.Walkable); add(n.Familiar); add(reach.Contains(n.Id));
                add(onEnter != null && (route.Net ? RouteNet.Path(route, RouteNet.Here(route), n.Id) != null : route.CanEnter(n)));
                add(route.Edges.IndexOf(route.RubbleGate(n)));
                add((gates ? SecurityTitle(route, n) ?? ZoneRoomTitle(n) : null) ?? (kindName != null ? kindName(n) : ""));
                add(SecurityLine(route, n)); add(ZoneLoot(n)); add(Goods(n));
                add(ReportedTag(n)); add(LeftTag(n)); add(WaryTag(route, n)); add(GrudgeTag(route, n)); add(AlarmTag(n)); add(n.Alarm != null ? (object)n.Alarm.State : null);
                add(!string.IsNullOrEmpty(RunSession.HoverOnlyTip(n))); add(ChaseTip(route, n.Id));
            }
            foreach (int id in dropped) _noScoutLine.Add(id);
            RouteMapDef m = RouteNetDrawing.DefOf(route);
            int bands = DevBands.Count;
            for (int i = 0; i < route.Edges.Count; i++)
            {
                Path p = PathOf(route, m, i, cfg);
                add(p.Edge.A); add(p.Edge.B); add(p.Edge.Kind); add(p.Edge.Cleared); add(route.Gone(p.Edge)); add(p.Color); add(p.Solid); add(p.Label); add(p.LabelColor);
            }
            DevBands.RemoveRange(bands, DevBands.Count - bands);
            for (int j = 0; j < route.Exits.Count; j++)
            {
                RouteExit x = route.Exits[j];
                Color color;
                add(x.Room); add(x.FromEntry); add(x.Entry); add(x.Goods != null ? SiteLoot.ClassName(x.Goods) : null); add(x.Blocked);
                add(RouteNet.ExitMove(route, j, cfg).Path != null);
                add(ExitWord(route, j)); add(GateWord(route, j, out color)); add(color); add(RunSession.ExitTip(route, j));
            }
            return s.ToString();
        }


        private static void Reuse(RectTransform viewRt)
        {
            if (_view.parent != viewRt.parent)
            {
                _view.SetParent(viewRt.parent, false);
                _view.SetSiblingIndex(viewRt.GetSiblingIndex());
                _view.anchoredPosition = viewRt.anchoredPosition;
            }
            viewRt.SetParent(null, false);
            UnityEngine.Object.Destroy(viewRt.gameObject);
        }





        public static void Draw(RectTransform viewRt, float vw, float vh, float safeTop, Route route, RulesConfig cfg, Func<RouteNode, string> kindName, Action<RouteNode> onEnter)
        {
            if (onEnter != null) _enterFn = onEnter;

            if (viewRt != null && !route.Net) route.DevNet();
            string sig = null;
            if (viewRt != null) ProbeLog.Try("路线图比对", () => sig = Signature(vw, vh, safeTop, route, cfg, kindName, onEnter));
            bool same = sig != null && sig == _sig && route == _sigRoute && cfg == _sigCfg && _view != null && _view != viewRt && !_anchorOn
                && _zoom == _sigZoom && (!RunSession.PickingEntry || (_px == _sigPx && _py == _sigPy));

            if (_tipLayer != null && _tipLayer.childCount > 0) same = false;
            Forget();
            bool verify = false;
#if !NR_RELEASE
            List<string> kept = null;
            if (same && DevInspect.Running && !DevNoVerify) { verify = true; kept = DevInspect.DevDumpMap(_view); }
#endif
            if (same && !verify)
            {
                Reuse(viewRt);
                _sig = sig; _sigRoute = route; _sigCfg = cfg;
                return;
            }
            DevAlarmDrawn.Clear();
            DevReportDrawn.Clear();
            DevWaryDrawn.Clear();
            DevPoints.Clear();
            DevPickLine = ""; DevBlinks = 0;
            DevBands.Clear();
            _devCards.Clear();
            _marks.Clear();
            _devCardOf.Clear();
            _gateRings.Clear();
            _devCenters.Clear();
            _devHits.Clear();
            DevLayoutExport.ClearMarks("node");
            KeysBegin(route);
            if (viewRt == null) return;
            RouteMapDef m = RouteNetDrawing.DefOf(route);

            Action<RouteNode> enter = onEnter;
            if (enter != null) onEnter = n => Walk(route, n, enter);

            if (viewRt.GetComponent<RectMask2D>() == null) viewRt.gameObject.AddComponent<RectMask2D>();


            float artL = float.MaxValue, artR = float.MinValue, artT = float.MaxValue, artB = float.MinValue;
            foreach (int r in RouteNetDrawing.Refs(m))
            {
                RouteNetDrawing.Box b = RouteNetDrawing.BoxOf(m, r);
                artL = Mathf.Min(artL, b.X0); artR = Mathf.Max(artR, b.X1);
                artT = Mathf.Min(artT, b.Y0); artB = Mathf.Max(artB, b.Y1);
            }
            artL -= 16f; artR += 16f; artT -= 4f; artB += 14f;
            const float padX = 30f, padBottom = 18f;
            float top = safeTop + 16f, bottom = vh - padBottom;

            bool picking = RunSession.PickingEntry && onEnter != null;
            if (picking) top += PickLine;

            RectTransform root = viewRt;
            float w = vw, h = vh;
            _view = viewRt;
            _panRt = null;
            _pxMax = _pyMax = 0f;
            _fill = !BagDock.Reserving;



            float fit = Mathf.Min((w - 2f * padX) / (artR - artL), (bottom - top) / (artB - artT));
            float low = DevForceScale > 0f ? DevForceScale : MinScale;
            float s = Mathf.Max(fit, low);
            if (_zoomRoute == route && _zoom > 0f && fit < low) s = Mathf.Clamp(_zoom, low, low * ZoomMax);
            if (_zoomRoute != route) { _zoom = 0f; _zoomRoute = route; }
            _sx = _sy = s;
            float artW = (artR - artL) * s, artH = (artB - artT) * s;
            bool pan = fit < low;

            bool tight = false;
            float cMin = float.MaxValue, cMax = float.MinValue;
            if (pan && DevForceScale <= 0f && (bottom - top) / (artB - artT) >= low)
            {
                foreach (int r in RouteNetDrawing.Refs(m))
                {
                    RouteNetDrawing.Box b = RouteNetDrawing.BoxOf(m, r);
                    float cx = (b.X0 + b.X1) / 2f;
                    cMin = Mathf.Min(cMin, cx); cMax = Mathf.Max(cMax, cx);
                }
                tight = (cMax - cMin) * low + 2f * EdgeWord <= w;
                if (tight) pan = false;
            }
            if (pan)
            {
                w = Mathf.Max(vw, artW + 2f * padX);
                h = Mathf.Max(vh, top + artH + padBottom);
                Ui.Box(viewRt, 0f, 0f, vw, vh, Ui.MapBg, true);
                _panRt = Ui.Rect(viewRt, "pan", 0f, 0f, w, h);
                root = _panRt;
                _pxMax = w - vw;
                _pyMax = h - vh;
                if (viewRt.GetComponent<RoutePanner>() == null) viewRt.gameObject.AddComponent<RoutePanner>();
            }
            _ox = Mathf.Round(padX + ((w - 2f * padX) - artW) / 2f - artL * s);
            if (tight) _ox = Mathf.Round((w - (cMax - cMin) * s) / 2f - cMin * s);
            _oy = Mathf.Round(top + ((h - padBottom - top) - artH) / 2f - artT * s);
            _zoom = s;
            _vw = vw; _vh = vh;
            _mapW = w;
            Vector2 entryArt = route.Entry >= 0 && route.Entry < route.Entries.Count ? ArtOf(m, RouteNet.EntryRef(route.Entry)) : new Vector2(artL, (artT + artB) / 2f);
            if (pan)
            {


                RouteNode here = route.Current >= 0 && route.Current < route.Nodes.Count ? route.Nodes[route.Current] : null;
                if (_anchorOn)
                {
                    Vector2 p = new Vector2(_ox + _anchorArt.x * s, _oy + _anchorArt.y * s);
                    _px = p.x - _anchorView.x; _py = p.y - _anchorView.y;
                    _anchorOn = false;
                }
                else if (_panRoute != route || _panNode != route.Current)
                {
                    Vector2 focusArt = here != null ? Center(here) : route.Core != null ? (entryArt + Center(route.Core)) / 2f : entryArt;
                    _px = _ox + focusArt.x * s - vw / 2f; _py = _oy + focusArt.y * s - vh / 2f;
                }
                _panRoute = route; _panNode = route.Current;
                ApplyPan();
            }
            _devLine = (_fill ? "收起、临时打开：" : "常驻：") + "等比 " + _sy.ToString("0.###") + "（路网图 " + m.Id + "，美术像素 " + Mathf.Round(artR - artL) + "×" + Mathf.Round(artB - artT) + "）"
                + (_panRt != null ? "，放不下，画板 " + Mathf.Round(w) + "×" + Mathf.Round(h) + "，能平移 横 " + Mathf.Round(_pxMax) + " 竖 " + Mathf.Round(_pyMax) : "");

            ReadZones(route);
            Backdrop(root, w, h, _siteZones.Count > 0 ? Ui.MapStripesFaint : Ui.MapStripes);

            RectTransform zoneLayer = Zoned(route) ? Ui.Rect(root, "zones", 0f, 0f, w, h) : null;
            Func<RouteNode, string> baseName = kindName;
            if (GateTrip.On(route)) kindName = n => SecurityTitle(route, n) ?? ZoneRoomTitle(n) ?? baseName(n);


            var paths = new List<Path>();
            for (int i = 0; i < route.Edges.Count; i++) paths.Add(PathOf(route, m, i, cfg));
            RememberArt(route, paths, entryArt);
            foreach (Path p in paths)
            {
                var pts = new Vector2[p.Points.Length];
                for (int i = 0; i < pts.Length; i++) pts[i] = Map(p.Points[i]);
                p.Points = pts;
                if (p.Label != null) p.LabelAt = Map(p.LabelAt);
            }

            foreach (Path p in paths) if (route.Gone(p.Edge)) { p.Label = null; p.Solid = false; }
            DashUnknown(route, paths);
            foreach (Path p in paths) if (p.Solid) DrawPath(root, p, Thick + 2f * Edge, Outline);
            DrawRoads(root, route, m, paths);


            var taken = new List<Taken>();
            _captainTop.Clear();
            DrawDroppedGates(root, route, m, taken);
            _lineRects.Clear();
            foreach (Path p in paths)
                for (int i = 0; i + 1 < p.Points.Length; i++)
                {
                    Rect lr = Bounds(p.Points[i], p.Points[i + 1], Thick / 2f + Edge + 4f);
                    taken.Add(new Taken(lr, 1f));
                    _lineRects.Add(Bounds(p.Points[i], p.Points[i + 1], Thick / 2f));
                }


            var dots = new List<Vector2>();
            foreach (int r in RouteNetDrawing.Refs(m)) dots.Add(Map(ArtOf(m, r)));
            _circles.Clear();
            _circles.AddRange(dots);
            var placed = new List<Rect>();
            foreach (Path p in paths)
                if (p.Label != null)
                {
                    float lw = Even(Ui.TextW(p.Label, 14f) + 16f);
                    Vector2 bestAt = p.LabelAt; float bestScore = float.MaxValue;
                    for (int k = 0; k + 1 < p.Points.Length; k++)
                    {
                        float len = Vector2.Distance(p.Points[k], p.Points[k + 1]);
                        foreach (float f in new[] { 0.5f, 0.25f, 0.75f })
                        {

                            foreach (float dy in new[] { 0f, -34f, 34f })
                            {
                                Vector2 at = Vector2.Lerp(p.Points[k], p.Points[k + 1], f) + new Vector2(0f, dy);
                                var rr = new Rect(at.x - lw / 2f - 4f, at.y - 15f, lw + 8f, 30f);
                                float score = 0f;
                                foreach (Vector2 d in dots) if (rr.Overlaps(new Rect(d.x - 16f, d.y - 16f, 32f, 32f))) score += 10f;
                                foreach (Rect q in placed) score += OverlapArea(rr, q) > 0f ? 10f : 0f;
                                if (dy != 0f)
                                {
                                    score += 1f;
                                    var ink = new Rect(at.x - lw / 2f, at.y - 11f, lw, 22f);
                                    foreach (Rect lr in _lineRects) if (OverlapArea(ink, lr) > 0f) score += 10f;
                                    if (ink.xMin < 0f || ink.xMax > w || ink.yMin < safeTop || ink.yMax > h) score += 100f;
                                }
                                score -= len * 0.001f;
                                if (score < bestScore) { bestScore = score; bestAt = at; }
                            }
                        }
                    }
                    p.LabelAt = bestAt;
                    int from = root.childCount;
                    p.LabelBack = Label(root, p.LabelAt.x, p.LabelAt.y, p.Label, p.LabelColor, out p.LabelRect);
                    p.LabelParts = new List<RectTransform>();
                    for (int k = from; k < root.childCount; k++) p.LabelParts.Add((RectTransform)root.GetChild(k));
                    placed.Add(Grow(p.LabelRect, 4f));
                    taken.Add(new Taken(Grow(p.LabelRect, 4f), 3f));
                }


            foreach (Path p in paths) RubbleHit(root, route, p, RunSession.PickingEntry ? null : onEnter);




            for (int i = 0; i < route.Entries.Count; i++)
            {
                bool drawn = i == route.Entry;
                Vector2 c = Map(ArtOf(m, RouteNet.EntryRef(i)));
                bool asExit = !picking && route.Exits.Exists(x => x.Entry == i);
                int ii = i;
                if (!asExit) PointMark(root, c, true, drawn || picking, Loc.T("nightrun.route.entry"), null, taken, paths,
                    picking ? (Action)(() => RunSession.PickEntry(ii)) : null, picking ? Loc.T("nightrun.rep.entry_pick") : null, "e" + i);
                if (picking) EntryBlink(root, c);
                if (drawn) EntryAt = c;
                DevPoints.Add("入口 " + i + (picking ? "（踩过点，亮、能点）" : drawn ? "（抽到的，实心）" : asExit ? "（没抽到，当撤离点）" : "（没抽到，暗）") + " 圈心 " + Mathf.Round(c.x) + "," + Mathf.Round(c.y));
            }
            if (picking) onEnter = null;

            for (int j = 0; j < route.Exits.Count; j++)
            {
                RouteExit x = route.Exits[j];
                if (picking && x.FromEntry) continue;
                bool lit = x.Room >= 0 && x.Room < route.Nodes.Count && route.Nodes[x.Room].Walkable;
                bool can = onEnter != null && lit && RouteNet.ExitMove(route, j, cfg).Path != null;
                Vector2 c = Map(ArtOf(m, RouteNet.ArtRef(route, RouteNet.ExitRef(j))));
                int jj = j;
                if (GateTrip.On(route)) { RectTransform gr = Ring(root, "gate_would_drop_ring_" + j, RingR + 10f, Ui.Bad); Place(gr, c); _gateRings[j] = gr; }
                Color gateColor;
                string gateWord = GateWord(route, j, out gateColor);
                bool own = x.Entry == route.Entry;
                PointMark(root, c, own, lit || own, own ? Loc.T("nightrun.route.entry") : gateWord ?? ExitWord(route, j), own ? (lit ? ExitWord(route, j) : null) : x.FromEntry ? null : SiteLoot.ClassName(x.Goods), taken, paths,
                    can ? (Action)(() => RunSession.ConfirmExit(route, jj, () => WalkExit(route, jj))) : null, RunSession.ExitTip(route, j), "x" + j);
                if (gateWord != null)
                {
                    Ui.Station(root, c.x, c.y, RingR + 2f, Ui.MapBg, 6f, gateColor);
                    _marks[_marks.Count - 1].Text.GetComponent<TextMeshProUGUI>().color = gateColor;
                }
                if (GateTrip.On(route) && j == GateTrip.CaptainOf(route)) CaptainBadge(root, route, j, c, taken);
                DevPoints.Add("撤离点 " + j + (x.FromEntry ? "（入口 " + x.Entry + "，不挂货类" : "（" + SiteLoot.ClassName(x.Goods)) + "，前面那间 #" + x.Room + "）" + (lit ? "亮" : "暗") + (can ? "、能点" : "、不能点"));
            }
            HereRoot = null;
            _hereCard = RouteNet.HereRoom(route);
            var shown = new List<RouteNode>(route.Nodes);
            shown.RemoveAll(n => n.Absent);
            foreach (RouteNode n in shown)
            {
                Vector2 c = Map(Center(n));
                if (n.Id == RouteNet.HereRoom(route)) { HereRoot = root; HereAt = c; }


                float keep = n.Id == _hereCard ? PulseOuter + 2f : RingR + 10f;
                taken.Add(new Taken(new Rect(c.x - keep, c.y - keep, 2f * keep, 2f * keep), 3f, n.Id));
            }

            _cardW.Clear();
            _devFit.Clear();
            _devFitWorst = -999f;
            _noScoutLine.Clear();
            foreach (RouteNode n in shown) _cardW[n.Id] = CardWidth(route, n, cfg, kindName);

            var order = new List<RouteNode>(shown);

            var free = new Dictionary<int, int>();
            foreach (RouteNode n in shown) free[n.Id] = CenterSpots(n, taken, w, h, safeTop).Count;
            order.Sort((a, b) => free[a.Id] != free[b.Id] ? free[a.Id].CompareTo(free[b.Id]) : a.Row != b.Row ? a.Row.CompareTo(b.Row) : a.Layer.CompareTo(b.Layer));
            HashSet<int> reach = Reachable(route);
            var pending = new List<RouteNode>(order);

            _tipLayer = null;

            _pickRect = new Rect();
            if (picking)
            {

                float pw = Ui.TextW(Loc.T("nightrun.rep.pick_entry"), 15f) + 16f;
                Vector2 off = _panRt != null ? new Vector2(Mathf.Round(_px), Mathf.Round(_py)) : Vector2.zero;
                _pickRect = new Rect(vw / 2f - pw / 2f + off.x, safeTop + 8f + off.y, pw, PickLine);
            }
            if (_pickRect.width > 0f) taken.Add(new Taken(_pickRect, 20f));
            var bare = new List<Taken>(taken);
            var cards = new Dictionary<int, Rect>();
            foreach (RouteNode n in order)
            {
                pending.Remove(n);
                Rect card = PlaceCard(n, Map(Center(n)), CW(n), CardH(n), taken, w, h, safeTop, pending);

                if (OnLine(card) && RunSession.ScoutCardLine(n) != null)
                {
                    _noScoutLine.Add(n.Id);
                    Rect shorter = PlaceCard(n, Map(Center(n)), CW(n), CardH(n), taken, w, h, safeTop, pending);
                    if (OnLine(shorter)) _noScoutLine.Remove(n.Id);
                    else card = shorter;
                }
                cards[n.Id] = card;
                taken.Add(new Taken(Grow(card, 6f), 3f));
                _devCards.Add(card);
            }
            Unstack(order, cards, bare, w, h, safeTop);
            _devCards.Clear();
            _devOnLine.Clear();
            foreach (RouteNode n in order)
            {
                float a = 0f;
                foreach (Rect lr in _lineRects) a += OverlapArea(cards[n.Id], lr);
                if (a > 0f) _devOnLine.Add("#" + n.Id + " " + Mathf.Round(a));
            }
            DrawZones(zoneLayer, route, cards);
            RectTransform chaseHits = Ui.Rect(root, "chase_hits", 0f, 0f, w, h);
            foreach (RouteNode n in order)
                DrawNode(root, route, n, cards[n.Id], cfg, kindName, onEnter, reach.Contains(n.Id), HubRow(route));
            MoveCoveredWords(paths, w, h, safeTop);
            NudgeLabels(paths, cards);
            BandHover(root, paths, cards);
            RaiseCaptainMarks();
            DrawChasers(root, chaseHits, route);

            if (picking) { _dot = _pulseA = _pulseB = _dotRed = null; }
            else DrawDot(root, route);
            KeysEnd(root, w, h);

            if (picking)
            {
                DevPickLine = Loc.T("nightrun.rep.pick_entry");
                Rect line;
                Label(viewRt, vw / 2f, safeTop + 8f + PickLine / 2f, DevPickLine, Ui.White, out line);
            }
            _tipLayer = Ui.Rect(root, "map_tip", 0f, 0f, w, h);
            _tipW = w; _tipH = h;
            _sig = sig; _sigRoute = route; _sigCfg = cfg;
            _sigZoom = _zoom; _sigPx = _px; _sigPy = _py;
#if !NR_RELEASE

            if (verify) DevInspect.DevSameMap(kept, viewRt);
#endif
        }

#if !NR_RELEASE

        internal static bool DevNoVerify;
#endif


        private const float PickLine = 28f, PickPeriod = 1f;


        internal static string DevPickLine = "";
        internal static int DevBlinks;


        private static void EntryBlink(RectTransform root, Vector2 c)
        {
            RectTransform lit = Ring(root, "entry_blink_ring", RingR + 10f, Ui.Ring);
            Place(lit, c);
            RectTransform dim = Ui.Rect(root, "entry_blink_dim", 0f, 0f, 0f, 0f);
            Ui.Disc(dim, 0f, 0f, RingR + 2f, RingOff);
            Place(dim, c);
            dim.gameObject.SetActive(false);
            RouteBlinker b = Ui.Rect(root, "entry_blink", 0f, 0f, 0f, 0f).gameObject.AddComponent<RouteBlinker>();
            b.Lit = lit.gameObject; b.Dim = dim.gameObject; b.Period = PickPeriod;
            DevBlinks++;
        }


        private static void Backdrop(RectTransform root, float w, float h, Color[] c)
        {
            Ui.Box(root, 0f, 0f, w, h, Ui.MapBg);
            const float t = 24f;
            DrawPath(root, new Path { Solid = true, Points = new[] { new Vector2(0f, Even(h * 0.16f)), new Vector2(Even(w * 0.30f), Even(h * 0.16f)), new Vector2(Even(w * 0.30f) + 60f, Even(h * 0.16f) - 60f), new Vector2(Even(w * 0.30f) + 60f, 0f) } }, t, c[0]);
            DrawPath(root, new Path { Solid = true, Points = new[] { new Vector2(Even(w * 0.68f), 0f), new Vector2(Even(w * 0.68f), Even(h * 0.62f)), new Vector2(w, Even(h * 0.62f)) } }, t, c[1]);
            DrawPath(root, new Path { Solid = true, Points = new[] { new Vector2(0f, Even(h * 0.90f)), new Vector2(Even(w * 0.44f), Even(h * 0.90f)), new Vector2(Even(w * 0.44f), h) } }, t, c[2]);
            DrawPath(root, new Path { Solid = true, Points = new[] { new Vector2(Even(w * 0.16f), h), new Vector2(Even(w * 0.16f), Even(h * 0.74f)), new Vector2(Even(w * 0.16f) + 50f, Even(h * 0.74f) - 50f), new Vector2(Even(w * 0.52f), Even(h * 0.74f) - 50f) } }, t, c[1]);
        }

        private sealed class Path
        {
            public Vector2[] Points;
            public Color Color;
            public bool Solid;
            public string Label;
            public Color LabelColor;
            public AmbushBand Band;
            public Vector2 LabelAt;
            public Rect LabelRect;
            public List<RectTransform> LabelParts;
            public RouteEdge Edge;
            public Image LabelBack;
        }


        private struct Taken
        {
            public Rect R; public float Weight;
            public int Owner;
            public Taken(Rect r, float weight, int owner = -1) { R = r; Weight = weight; Owner = owner; }
        }

        private static Rect Bounds(Vector2 a, Vector2 b, float half)
        {
            float x0 = Mathf.Min(a.x, b.x) - half, y0 = Mathf.Min(a.y, b.y) - half;
            return new Rect(x0, y0, Mathf.Abs(b.x - a.x) + 2f * half, Mathf.Abs(b.y - a.y) + 2f * half);
        }

        private static Rect Grow(Rect r, float d) { return new Rect(r.x - d, r.y - d, r.width + 2f * d, r.height + 2f * d); }

        private static float OverlapArea(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }





        private static void RubbleHit(RectTransform root, Route route, Path p, Action<RouteNode> onEnter)
        {
            RouteEdge e = p.Edge;
            if (e == null || e.Kind != EdgeKind.Rubble || e.Cleared || onEnter == null) return;
            RouteNode target = null;
            if (e.B >= 0 && route.RubbleGate(route.Nodes[e.B]) == e) target = route.Nodes[e.B];
            else if (e.A >= 0 && route.RubbleGate(route.Nodes[e.A]) == e) target = route.Nodes[e.A];
            if (target == null) return;
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (Vector2 v in p.Points)
            {
                x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x);
                y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
            }

            if (x1 - x0 > 4f * RingR) { x0 += RingR + 2f; x1 -= RingR + 2f; }
            else { x0 -= 10f; x1 += 10f; }
            y0 -= 10f; y1 += 10f;
            if (p.Label != null)
            {
                y0 = Mathf.Min(y0, p.LabelRect.yMin - 2f);
                y1 = Mathf.Max(y1, p.LabelRect.yMax + 2f);
            }
            Image hit = Ui.Box(root, Mathf.Round(x0), Mathf.Round(y0), Mathf.Round(x1 - x0), Mathf.Round(y1 - y0), new Color(0f, 0f, 0f, 0f), true);
            SpriteButton b = hit.gameObject.AddComponent<SpriteButton>();
            b.Tint = p.LabelBack;
            b.TintNormal = LabelBack;
            b.TintHover = LabelBackHover;
            b.OnClick = () => onEnter(target);
        }




        private static void BandHover(RectTransform root, List<Path> paths, Dictionary<int, Rect> cards)
        {
            foreach (Path p in paths)
            {
                if (p.Label == null || p.Band == AmbushBand.Quiet || UnderCard(p.LabelRect, cards)) continue;
                string tip = Loc.T(p.Band == AmbushBand.Danger ? "nightrun.route.band_danger_tip" : "nightrun.route.band_stir_tip");
                Rect r = p.LabelRect;
                Action<bool> hover = on => ShowTip(on, tip, r, CardTipW);
                Ui.Box(root, r.x, r.y, r.width, r.height, new Color(0f, 0f, 0f, 0f), true).gameObject.AddComponent<RowHover>().OnHover = hover;
            }
        }






        private static Path PathOf(Route route, RouteMapDef m, int i, RulesConfig cfg)
        {
            RouteEdge e = route.Edges[i];
            LinkDef l = i < m.Links.Length ? m.Links[i] : new LinkDef(e.A, e.B, e.Kind);
            RouteNetDrawing.Pt[] raw = RouteNetDrawing.PointsOf(m, l);
            var pts = new Vector2[raw.Length];
            bool same = l.A == e.A;
            for (int k = 0; k < raw.Length; k++) { RouteNetDrawing.Pt p = raw[same ? k : raw.Length - 1 - k]; pts[k] = new Vector2(p.X, p.Y); }
            bool open = route.Usable(e);
            var path = new Path { Points = pts, Solid = open, Color = Closed, Edge = e, LabelColor = Ui.Dim };

            if (e.Kind == EdgeKind.Rubble)
            {

                path.Color = Door;
                path.Solid = e.Cleared;
                path.Label = e.Cleared ? Loc.T("nightrun.route.rubble_cleared") : Loc.T("nightrun.route.rubble_open");
                path.LabelColor = Door;
            }
            else if (e.Kind == EdgeKind.Known)
            {
                if (open) path.Color = Hatch;
                path.Label = open ? Loc.T("nightrun.route.shaft") : Loc.T("nightrun.route.shaft_closed");
                path.LabelColor = open ? Hatch : Ui.Dim;
            }
            else
            {
                float hub = RowY + Mathf.Round(HubRow(route) * RowStep) + NodeH / 2f;
                float my = (pts[0].y + pts[pts.Length - 1].y) / 2f;
                path.Color = my < hub - 1f ? Upper : my > hub + 1f ? Lower : Trunk;
                path.Solid = true;

                bool otherEntry = RouteNet.IsEntry(e.A) && RouteNet.EntryIndex(e.A) != route.Entry
                    && !route.Exits.Exists(x => x.Entry == RouteNet.EntryIndex(e.A));
                if (otherEntry) path.Color = Closed;
            }


            if (RouteNet.Familiar(route, e))
            {
                AmbushScore sc = RouteNet.Score(route, e.A, e.B, cfg);
                path.Label = BandText(sc.Band);
                path.Band = sc.Band;
                path.LabelColor = BandColor(sc.Band);
                DevBands.Add(RunSession.NetName(e.A) + "—" + RunSession.NetName(e.B) + " " + path.Label + "（" + (sc.P * 100).ToString("0.#") + "%）");
            }
            if (path.Label != null)
            {

                int best = 0; float bestLen = -1f;
                for (int k = 0; k + 1 < pts.Length; k++) { float len = Vector2.Distance(pts[k], pts[k + 1]); if (len > bestLen) { bestLen = len; best = k; } }
                path.LabelAt = (pts[best] + pts[best + 1]) / 2f;
            }
            return path;
        }


        internal static string BandText(AmbushBand b)
        {
            return b == AmbushBand.Danger ? Loc.T("nightrun.route.band_danger") : b == AmbushBand.Stir ? Loc.T("nightrun.route.band_stir") : Loc.T("nightrun.route.band_quiet");
        }


        private static Color BandColor(AmbushBand b) { return b == AmbushBand.Danger ? Ui.Bad : b == AmbushBand.Stir ? Ui.Warn : Ui.Dim; }





        private static void DrawPath(RectTransform root, Path p, float thick, Color color)
        {
            Vector2[] pts = p.Points;
            int last = pts.Length - 1;
            Vector2 prevEnd = Vector2.zero;
            for (int i = 0; i < last; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                float len = Mathf.Abs(b.x - a.x) + Mathf.Abs(b.y - a.y);
                if (len < 1f) continue;
                bool diagonal = Mathf.Abs(b.x - a.x) > 0.5f && Mathf.Abs(b.y - a.y) > 0.5f;
                if (diagonal) { Stairs(root, a, b, thick, color, !p.Solid); prevEnd = b; continue; }
                Vector2 dir = (b - a) / len;

                float cut = Mathf.Min(Chamfer, Even(len / 2f));
                Vector2 start = i > 0 && !Diag(pts, i - 1) ? a + dir * cut : a;
                Vector2 end = i + 1 < last && !Diag(pts, i + 1) ? b - dir * cut : b;
                if (i > 0 && !Diag(pts, i - 1)) Stairs(root, prevEnd, start, thick, color, !p.Solid);
                Segment(root, start, end, thick, color, !p.Solid);
                prevEnd = end;
            }
        }

        private static bool Diag(Vector2[] pts, int i)
        {
            return i >= 0 && i + 1 < pts.Length && Mathf.Abs(pts[i + 1].x - pts[i].x) > 0.5f && Mathf.Abs(pts[i + 1].y - pts[i].y) > 0.5f;
        }


        private static void Stairs(RectTransform root, Vector2 a, Vector2 b, float thick, Color color, bool dashed)
        {
            int steps = Mathf.RoundToInt(Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y)) / 2f);
            if (steps <= 0) return;
            float sx = (b.x - a.x) / steps, sy = (b.y - a.y) / steps, half = thick / 2f;
            for (int k = 0; k <= steps; k++)
            {
                if (dashed && k % 9 >= 5) continue;
                Ui.Box(root, Even(a.x + sx * k - half), Even(a.y + sy * k - half), thick, thick, color);
            }
        }





        private static void Segment(RectTransform root, Vector2 a, Vector2 b, float thick, Color color, bool dashed)
        {
            float half = thick / 2f;
            bool horizontal = Mathf.Abs(a.y - b.y) < 0.5f;
            float from = horizontal ? Mathf.Min(a.x, b.x) : Mathf.Min(a.y, b.y);
            float to = horizontal ? Mathf.Max(a.x, b.x) : Mathf.Max(a.y, b.y);
            float fixedAt = Even((horizontal ? a.y : a.x) - half);
            if (!dashed)
            {
                Piece(root, horizontal, Even(from - half), Even(to + half), fixedAt, thick, color);
                return;
            }
            const float dash = 10f, gap = 8f;
            for (float t = from; t < to; t += dash + gap)
                Piece(root, horizontal, Even(t), Even(Mathf.Min(to, t + dash)), fixedAt, thick, color);
        }

        private static void Piece(RectTransform root, bool horizontal, float from, float to, float fixedAt, float thick, Color color)
        {
            if (to <= from) return;
            if (horizontal) Ui.Box(root, from, fixedAt, to - from, thick, color);
            else Ui.Box(root, fixedAt, from, thick, to - from, color);
        }


        private static void NudgeLabels(List<Path> paths, Dictionary<int, Rect> cards)
        {
            foreach (Path p in paths)
            {
                if (p.Label == null || p.LabelParts == null || !UnderCard(p.LabelRect, cards)) continue;

                for (int step = 0; step < 40; step++)
                {
                    float d = (step / 4 + 1) * 2f;
                    Vector2 by = step % 4 == 0 ? new Vector2(0f, d) : step % 4 == 1 ? new Vector2(0f, -d) : step % 4 == 2 ? new Vector2(d, 0f) : new Vector2(-d, 0f);
                    Rect r = p.LabelRect;
                    r.position += by;
                    if (UnderCard(r, cards) || _circles.Exists(c => r.Overlaps(new Rect(c.x - RingR, c.y - RingR, 2f * RingR, 2f * RingR)))) continue;
                    foreach (RectTransform part in p.LabelParts) part.anchoredPosition += new Vector2(by.x, -by.y);
                    p.LabelRect = r;
                    break;
                }
            }

            foreach (Path p in paths)
                if (p.Label != null && p.LabelParts != null && !UnderCard(p.LabelRect, cards))
                    foreach (RectTransform part in p.LabelParts) part.SetAsLastSibling();
        }


        private static bool UnderCard(Rect label, Dictionary<int, Rect> cards)
        {
            Rect a = Grow(label, 2f);
            foreach (Rect card in cards.Values) if (OverlapArea(a, card) > 0f) return true;
            return false;
        }


        private static Image Label(RectTransform root, float cx, float cy, string text, Color color, out Rect rect)
        {
            float w = Even(Ui.TextW(text, 14f) + 16f), x = Even(cx - w / 2f), y = Even(cy - 11f);
            rect = new Rect(x, y, w, 22f);
            Ui.Box(root, x - 2f, y - 2f, w + 4f, 26f, Outline);
            Image back = Ui.Box(root, x, y, w, 22f, LabelBack);
            T(root, x, y, w, 22f, 14f, TextAlignmentOptions.Center, color, text);
            return back;
        }







        private static void PointMark(RectTransform root, Vector2 c, bool isEntry, bool lit, string text, string sub, List<Taken> taken, List<Path> paths, Action onClick, string tip, string key)
        {
            if (isEntry) Ui.Disc(root, c.x, c.y, RingR + 2f, lit ? Ui.Ring : RingOff);
            else Ui.Station(root, c.x, c.y, RingR + 2f, Ui.MapBg, 6f, lit ? Ui.Ring : RingOff);
            float tw = Mathf.Max(40f, Ui.TextW(text, 14f) + 8f), lineH = 20f;
            if (sub != null) tw = Mathf.Max(tw, Ui.TextW(sub, 13f) + 8f);
            float th = sub != null ? 2f * lineH : lineH;

            float off = isEntry && lit ? PulseOuter + 2f : RingR + 6f;
            Vector2[] spots =
            {
                new Vector2(c.x - tw / 2f, c.y + off),
                new Vector2(c.x - tw / 2f, c.y - off - th),
                new Vector2(c.x - off - 2f - tw, c.y - th / 2f),
                new Vector2(c.x + off + 2f, c.y - th / 2f),
            };

            float mapW = _mapW;
            for (int i = 0; i < 2; i++) spots[i].x = Mathf.Clamp(spots[i].x, 2f, Mathf.Max(2f, mapW - tw - 2f));
            Vector2 at = spots[0];
            foreach (Vector2 s in spots)
                if (s.x >= 0f && s.x + tw <= mapW && !Crossed(new Rect(s.x - 3f, s.y - 3f, tw + 6f, th + 6f), paths)) { at = s; break; }
            var mark = new Mark { C = c, At = at, W = tw, H = th, Spots = spots, Key = key };
            mark.Text = T(root, at.x, at.y, tw, lineH, 14f, TextAlignmentOptions.Center, lit ? Ui.White : Ui.Dim, text).rectTransform;
            if (sub != null) mark.Sub = T(root, at.x, at.y + lineH, tw, lineH, 13f, TextAlignmentOptions.Center, Ui.Cyan, sub).rectTransform;
            _marks.Add(mark);
            Rect whole = MarkArea(c, new Rect(at.x, at.y, tw, th));
            float x0 = whole.xMin, y0 = whole.yMin, x1 = whole.xMax, y1 = whole.yMax;
            taken.Add(new Taken(whole, 3f));
            if (onClick == null) return;
            Image img = Ui.Box(root, x0, y0, x1 - x0, y1 - y0, new Color(0f, 0f, 0f, 0f), true);
            mark.Hit = img.rectTransform;
            SpriteButton b = img.gameObject.AddComponent<SpriteButton>();
            b.OnClick = onClick;
            var area = new Rect(x0, y0, x1 - x0, y1 - y0);
            if (tip != null) b.OnHover = on => ShowTip(on, tip, area);

            KeyAdd(key, c, new Rect(c.x - RingR - 2f, c.y - RingR - 2f, 2f * RingR + 4f, 2f * RingR + 4f), onClick, b.OnHover);
        }


        static partial void DevMarkWords(string key, Rect words);


        private sealed class Mark
        {
            public Vector2 C, At;
            public float W, H;
            public Vector2[] Spots;
            public string Key;
            public RectTransform Text, Sub, Hit;
        }

        private static readonly List<Mark> _marks = new List<Mark>();


        private static Rect MarkArea(Vector2 c, Rect word)
        {
            return Rect.MinMaxRect(Mathf.Min(c.x - RingR, word.xMin) - 4f, Mathf.Min(c.y - RingR, word.yMin) - 4f,
                Mathf.Max(c.x + RingR, word.xMax) + 4f, Mathf.Max(c.y + RingR, word.yMax) + 4f);
        }





        private static void MoveCoveredWords(List<Path> paths, float w, float h, float safeTop)
        {
            foreach (Mark m in _marks)
            {
                if (!UnderCard(new Rect(m.At.x, m.At.y, m.W, m.H))) { DevMarkWords(m.Key, new Rect(m.At.x, m.At.y, m.W, m.H)); continue; }
                Vector2? pick = null;
                foreach (Vector2 s in m.Spots)
                {
                    var r = new Rect(s.x, s.y, m.W, m.H);
                    if (r.xMin < 0f || r.xMax > w || r.yMin < safeTop || r.yMax > h || UnderCard(r)) continue;
                    if (!Crossed(Grow(r, 3f), paths)) { pick = s; break; }
                    if (pick == null) pick = s;
                }
                if (pick != null)
                {
                    m.At = pick.Value;
                    m.Text.anchoredPosition = new Vector2(m.At.x, -m.At.y);
                    if (m.Sub != null) m.Sub.anchoredPosition = new Vector2(m.At.x, -(m.At.y + m.H / 2f));
                    if (m.Hit != null)
                    {
                        Rect a = MarkArea(m.C, new Rect(m.At.x, m.At.y, m.W, m.H));
                        m.Hit.anchoredPosition = new Vector2(a.x, -a.y);
                        m.Hit.sizeDelta = new Vector2(a.width, a.height);
                    }
                }
                DevMarkWords(m.Key, new Rect(m.At.x, m.At.y, m.W, m.H));
            }
        }


        private static bool CoversPoint(Rect r)
        {
            const float half = RingR - 4f;
            foreach (Mark m in _marks) if (OverlapArea(r, new Rect(m.C.x - half, m.C.y - half, 2f * half, 2f * half)) > 0f) return true;
            return false;
        }

        private static bool UnderCard(Rect word)
        {
            Rect ink = Rect.MinMaxRect(word.xMin + 3f, word.yMin + 3f, word.xMax - 3f, word.yMax - 3f);
            foreach (Rect card in _devCards) if (OverlapArea(card, ink) > 0f) return true;
            return false;
        }


        private static RectTransform _tipLayer;
        private static float _tipW, _tipH;
        private static string _devTip = "";

        internal static string DevTip { get { return _devTip; } }


        private const float CardTipW = 260f;

        private static void ShowTip(bool on, string tip, Rect anchor, float width = TipBox.W)
        {
            if (_tipLayer == null) return;
            if (!on || string.IsNullOrEmpty(tip)) { TipBox.Clear(_tipLayer); return; }
            _devTip = tip;
            TipBox.Show(_tipLayer, tip, anchor.x, anchor.y, anchor.width, anchor.height, _tipW, _tipH, null, false, width);
        }


        internal static void DevOpenTip() { ShowTip(true, "x", new Rect(0f, 0f, 10f, 10f)); }


        internal static string DevHoverNode(Route route, int id)
        {
            if (route == null || id < 0 || id >= route.Nodes.Count) return null;
            string tip = RunSession.CardTip(route, route.Nodes[id]);
            Rect card;
            if (tip != null && _devCardOf.TryGetValue(id, out card)) ShowTip(true, tip, card, CardTipW);
            GateRingOn(WouldDropOf(route, route.Nodes[id]));
            return tip;
        }

        private static readonly Dictionary<int, Rect> _devCardOf = new Dictionary<int, Rect>();


        private static readonly Dictionary<int, RectTransform> _gateRings = new Dictionary<int, RectTransform>();


        private static int WouldDropOf(Route route, RouteNode n)
        {
            if (route == null || n == null || !GateTrip.On(route) || KeyCards.DeptOfTheme(n.Theme) <= 0) return -1;
            return GateTrip.WouldDrop(route, n.Id);
        }

        private static void GateRingOn(int j)
        {
            foreach (KeyValuePair<int, RectTransform> kv in _gateRings)
                if (kv.Value != null) kv.Value.gameObject.SetActive(kv.Key == j);
        }


        private static bool Crossed(Rect r, List<Path> paths)
        {
            if (paths == null) return false;
            foreach (Path p in paths)
            {
                if (p == null || p.Points == null) continue;
                for (int i = 0; i + 1 < p.Points.Length; i++)
                {
                    Vector2 a = p.Points[i], b = p.Points[i + 1];
                    int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 2f));
                    for (int k = 0; k <= n; k++)
                        if (r.Contains(Vector2.Lerp(a, b, k / (float)n))) return true;
                }
            }
            return false;
        }

        private static void DrawNode(RectTransform root, Route route, RouteNode n, Rect card, RulesConfig cfg,
            Func<RouteNode, string> kindName, Action<RouteNode> onEnter, bool reachable, float hubRow)
        {
            Vector2 c = Map(Center(n));
            _devCenters[n.Id] = new KeyValuePair<Vector2, Vector2>(Center(n), c);
            _devRoot = root;



            bool canEnter = onEnter != null && (route.Net ? RouteNet.Path(route, RouteNet.Here(route), n.Id) != null : route.CanEnter(n));
            bool here = n.Walkable && n.Id == RouteNet.HereRoom(route);


            bool dim = !reachable && !n.Walkable;

            int drawn = root.childCount;
            _bright.Clear();
            Trail trail = TrailOf(n, here, canEnter, onEnter != null && route.Current >= 0);


            string goods = Goods(n);
            _devCards.Add(card);
            _devCardOf[n.Id] = card;

            if (n.Id == RouteNet.HereRoom(route) && HereRoot == root) HereAt = new Vector2(Mathf.Min(card.xMin, c.x - RingR), c.y);

            if (NightRunMod.Dev)
            {
                Rect area = Rect.MinMaxRect(Mathf.Min(card.xMin, c.x - RingR), Mathf.Min(card.yMin, c.y - RingR), Mathf.Max(card.xMax, c.x + RingR), Mathf.Max(card.yMax, c.y + RingR));
                DevLayoutExport.Mark(root, area.x, area.y, area.width, area.height, "node", kindName != null ? kindName(n) : n.Kind.ToString(),
                    n.Kind + "," + (canEnter ? 1 : 0) + ",id=" + n.Id + ",done=" + (n.Done ? 1 : 0) + ",here=" + (here ? 1 : 0) + ",ring=" + Mathf.Round(c.x) + ":" + Mathf.Round(c.y));
            }



            Color lc = n.Row < hubRow ? Upper : n.Row > hubRow ? Lower : Trunk;
            ZoneLook zone = LookOf(n);
            if (zone != null) lc = zone.Color;
            else if (_siteZones.Count > 0) lc = Trunk;
            if (dim) lc = Closed;
            const float lw = 4f;
            bool up = card.yMax <= c.y;
            if (c.x >= card.xMin + 8f && c.x <= card.xMax - 10f)
            {
                if (up) Ui.Box(root, c.x - lw / 2f, card.yMax, lw, c.y - RingR - card.yMax + 2f, lc);
                else Ui.Box(root, c.x - lw / 2f, c.y + RingR - 2f, lw, card.yMin - c.y - RingR + 2f, lc);
            }
            else
            {
                float dx = card.xMin > c.x ? 2f : -2f, dy = up ? -2f : 2f, edgeY = up ? card.yMax : card.yMin;
                float px = c.x + dx * 5f, py = c.y + dy * 5f;
                for (int k = 0; k < 60 && (up ? py > edgeY : py < edgeY); k++, px += dx, py += dy)
                    Ui.Box(root, px - lw / 2f, py - lw / 2f, lw, lw, lc);

                float edgeX = dx > 0f ? card.xMin + 6f : card.xMax - 6f;
                if (dx > 0f ? px < edgeX : px > edgeX)
                    Ui.Box(root, Mathf.Min(px, edgeX), up ? edgeY : edgeY - lw, Mathf.Abs(edgeX - px), lw, lc);
            }
            TrailStation(root, c, trail, n.Unknown ? UnknownLook.Color : Ui.MapBg, dim);


            float body = Ui.Card(root, card.x, card.y, card.width, card.height, kindName(n), canEnter, dim, CardHead, 15f, 2f, BattleView.UpperCardBody(n.Theme),
                trail == Trail.Next ? Ui.Cyan : zone != null ? zone.Head : null, trail == Trail.Next ? Ui.MapBg : (Color?)null);
            ZoneFrame(root, n, card);
            if (GateTrip.On(route) && n.Id == GateTrip.SecurityRoomOf(route)) PassBadge(root, route, card);
            float bx = card.x + 8f, by = body + 2f;

            bool icon = n.Kind != RoomKind.Stop && n.CardText == null;
            if (icon) Icon(root, n, bx, by, dim);
            float tx = n.CardText != null ? bx : bx + 34f, tw = card.xMax - 6f - tx;



            string reported = ReportedTag(n), wary = WaryTag(route, n), grudge = GrudgeTag(route, n);
            if (reported != null) DevReportDrawn.Add(n.Id);
            if (wary != null) DevWaryDrawn.Add(n.Id);
            if (n.Done)
            {
                string doneText = SecurityLine(route, n) ?? (here ? Loc.T("nightrun.route.node_here") : Loc.T("nightrun.route.node_done"));
                TextMeshProUGUI dt = T(root, tx, by, tw, 28f, 14f, TextAlignmentOptions.Left, Ui.Good, doneText);
                Fit(dt, tx, card, n);

                float rx = tx + Mathf.Ceil(dt.GetPreferredValues(doneText).x) + 6f;
                foreach (string tag in new[] { reported, LeftTag(n) })
                {
                    if (tag == null) continue;
                    TextMeshProUGUI rt = T(root, rx, by, card.xMax - 4f - rx, 28f, 13f, TextAlignmentOptions.Left, Ui.Bad, tag);
                    Fit(rt, rx, card, n);
                    Keep(rt);
                    rx += Mathf.Ceil(rt.GetPreferredValues(tag).x) + 6f;
                }
            }
            else if (n.Kind == RoomKind.Stop) { }
            else if (n.Kind == RoomKind.Rest)
                Fit(T(root, tx, by, tw, 28f, 14f, TextAlignmentOptions.Left, dim ? Ui.Dim : Ui.White, Loc.T("nightrun.route.rest_heal", cfg.RestHeal)), tx, card, n);
            else
            {


                string alarm = AlarmTag(n);
                if (alarm != null) DevAlarmDrawn.Add(n.Id);
                float x = tx;
                string loot = SecurityLine(route, n) ?? ZoneLoot(n);
                if (loot != null)
                {
                    TextMeshProUGUI lt = T(root, x, by, tw, 28f, 14f, TextAlignmentOptions.Left, dim ? Ui.Dim : ZoneLootColor, loot);
                    Fit(lt, x, card, n);
                    x += Mathf.Ceil(lt.GetPreferredValues(loot).x) + 6f;
                }
                else
                {
                if (n.Side) { float sideW = SideW(); T(root, x, by, sideW, 28f, 13f, TextAlignmentOptions.Left, Ui.Dim, Loc.T("nightrun.route.side_branch")); x += sideW; }
                int skulls = root.childCount;
                float sw = Ui.Skulls(root, x, by + 6f, n.Danger, 16f);
                for (int k = skulls; k < root.childCount; k++) Keep(root.GetChild(k));
                if (sw <= 0f) { T(root, x, by, 50f, 28f, 13f, TextAlignmentOptions.Left, Ui.Dim, Loc.T("nightrun.route.danger_tier", n.Danger)); sw = 50f; }
                x += sw + 4f;
                }
                if (alarm != null)
                {
                    TextMeshProUGUI at = T(root, x, by, card.xMax - 4f - x, 28f, 13f, TextAlignmentOptions.Left, n.Alarm.State == AlarmState.Cut ? Ui.Dim : Ui.Bad, alarm);
                    Fit(at, x, card, n);
                    if (n.Alarm.State != AlarmState.Cut) Keep(at);
                    x += Mathf.Ceil(at.GetPreferredValues(alarm).x) + 6f;
                }
                foreach (string tag in new[] { grudge, reported, wary, LeftTag(n) })
                {
                    if (tag == null) continue;
                    TextMeshProUGUI t2 = T(root, x, by, card.xMax - 4f - x, 28f, 13f, TextAlignmentOptions.Left, Ui.Bad, tag);
                    Fit(t2, x, card, n);
                    Keep(t2);
                    x += Mathf.Ceil(t2.GetPreferredValues(tag).x) + 6f;
                }
            }
            if (goods != null)
                Fit(T(root, card.x + 8f, by + CardBody - 4f, card.width - 16f, GoodsH, 13f, TextAlignmentOptions.Left, Ui.Cyan, goods), card.x + 8f, card, n);
            TrailCard(root, drawn, card, trail);

            if (canEnter)
            {


                RouteNode node = n;
                float lit = Bare(n) ? 2f : CardHead;
                Image tint = Ui.Box(root, card.x + 2f, card.y + lit, card.width - 4f, card.height - lit - 2f, new Color(1f, 1f, 1f, 0f));
                RectTransform area = Ui.Rect(root, "node_hit", card.x, card.y, card.width, card.height);
                float rr = trail == Trail.Next ? NextRing : RingR;
                Rect ring = new Rect(c.x - rr, c.y - rr, 2f * rr, 2f * rr);
                HitPart(area, card, c);
                if (c.x >= card.xMin + 8f && c.x <= card.xMax - 10f)
                    HitPart(area, Rect.MinMaxRect(ring.xMin, up ? card.yMax : ring.yMax, ring.xMax, up ? ring.yMin : card.yMin), c);
                GameObject ringHit = HitPart(area, ring, c);
                SpriteButton b = area.gameObject.AddComponent<SpriteButton>();
                b.Tint = tint;
                b.TintNormal = new Color(1f, 1f, 1f, 0f);
                b.TintHover = new Color(1f, 1f, 1f, 0.07f);
                b.OnClick = () => onEnter(node);

                Rect cardRect = card;
                string chase = ChaseTip(route, n.Id);
                b.OnHover = on => { string tip = on ? RunSession.CardTip(route, node) : null; if (on && chase != null) tip = string.IsNullOrEmpty(tip) ? chase : tip + "\n" + chase; ShowTip(on, tip, cardRect, CardTipW); GateRingOn(on ? WouldDropOf(route, node) : -1); };
                _devHits[n.Id] = ringHit;
                KeyAdd("n" + n.Id, c, card, b.OnClick, b.OnHover);
            }
            else if (RunSession.HoverOnlyTip(n) != null)
            {

                RouteNode node = n;
                Rect cardRect = card;

                RectTransform area = Ui.Rect(root, "scout_hover", card.x, card.y, card.width, card.height);
                HitPart(area, card, c);
                foreach (Transform part in area)
                    part.gameObject.AddComponent<RowHover>().OnHover = on => ShowTip(on, on ? RunSession.HoverOnlyTip(node) : null, cardRect, CardTipW);
            }
        }


        private static readonly List<Vector2> _circles = new List<Vector2>();






        private static GameObject HitPart(RectTransform area, Rect r, Vector2 own)
        {
            var parts = new List<Rect> { r };
            const float half = RingR + 2f;
            foreach (Vector2 d in _circles)
                if ((d - own).sqrMagnitude > 1f) parts = Cut(parts, new Rect(d.x - half, d.y - half, 2f * half, 2f * half));
            Vector2 o = new Vector2(area.anchoredPosition.x, -area.anchoredPosition.y);
            GameObject first = null;
            foreach (Rect p in parts)
            {
                if (p.width < 1f || p.height < 1f) continue;
                GameObject go = Ui.Box(area, p.x - o.x, p.y - o.y, p.width, p.height, new Color(0f, 0f, 0f, 0f), true).gameObject;
                if (first == null) first = go;
            }
            return first;
        }


        private static List<Rect> Cut(List<Rect> parts, Rect hole)
        {
            var left = new List<Rect>();
            foreach (Rect p in parts)
            {
                if (OverlapArea(p, hole) <= 0f) { left.Add(p); continue; }
                float y0 = Mathf.Max(p.yMin, hole.yMin), y1 = Mathf.Min(p.yMax, hole.yMax);
                if (hole.yMin > p.yMin) left.Add(Rect.MinMaxRect(p.xMin, p.yMin, p.xMax, hole.yMin));
                if (hole.yMax < p.yMax) left.Add(Rect.MinMaxRect(p.xMin, hole.yMax, p.xMax, p.yMax));
                if (hole.xMin > p.xMin) left.Add(Rect.MinMaxRect(p.xMin, y0, hole.xMin, y1));
                if (hole.xMax < p.xMax) left.Add(Rect.MinMaxRect(hole.xMax, y0, p.xMax, y1));
            }
            return left;
        }





        private static Rect PlaceCard(RouteNode n, Vector2 c, float cw, float ch, List<Taken> taken, float w, float h, float safeTop, List<RouteNode> pending)
        {



            var reserved = new List<Taken>();
            foreach (RouteNode m in pending)
            {
                List<Rect> spots = CenterSpots(m, taken, w, h, safeTop);
                foreach (Rect q in spots) reserved.Add(new Taken(q, spots.Count == 1 ? 500f : 150f));
            }
            Rect best = new Rect(); float bestScore = float.MaxValue;
            foreach (Rect r in Spots(c, cw, ch, CardOff(n.Id)))
            {
                float s = Prefer(r, c) + Score(r, n.Id, taken, w, h, safeTop);
                foreach (Taken t in reserved) s += OverlapArea(r, t.R) / (t.R.width * t.R.height) * t.Weight;
                if (s < bestScore) { bestScore = s; best = r; }
            }

            if (OnLine(best))
                foreach (Rect r in FarSpots(c, cw, ch, CardOff(n.Id), w, h, safeTop))
                {
                    if (OnLine(r)) continue;
                    float s = Prefer(r, c) + Score(r, n.Id, taken, w, h, safeTop);
                    foreach (Taken t in reserved) s += OverlapArea(r, t.R) / (t.R.width * t.R.height) * t.Weight;
                    if (s < bestScore) { bestScore = s; best = r; }
                }

            if (CoversPoint(best))
            {
                float second = float.MaxValue;
                var inside = Rect.MinMaxRect(4f, safeTop, w - 4f, h - 4f);
                foreach (Rect r in Spots(c, cw, ch, CardOff(n.Id)))
                {

                    if (CoversPoint(r) || OverlapArea(r, inside) < r.width * r.height - 0.5f || _devCards.Exists(o => OverlapArea(o, r) > 0f)) continue;
                    float s = Prefer(r, c) + Score(r, n.Id, taken, w, h, safeTop);
                    if (s < second) { second = s; best = r; }
                }
            }
            return best;
        }


        private static List<Rect> FarSpots(Vector2 c, float cw, float ch, float off, float w, float h, float safeTop)
        {
            var list = new List<Rect>();
            var inside = Rect.MinMaxRect(4f, safeTop, w - 4f, h - 4f);
            for (float more = 0f; more <= 48f; more += 8f)
                for (float x = c.x - cw + 16f; x <= c.x - 16f; x += 8f)
                    for (int side = 0; side < 2; side++)
                    {
                        var r = new Rect(Even(x), Even(side == 0 ? c.y - off - more - ch : c.y + off + more), cw, ch);
                        if (OverlapArea(r, inside) >= r.width * r.height - 0.5f) list.Add(r);
                    }
            return list;
        }


        private static Rect _pickRect;

        private static bool Blocks(Rect r) { return CoversPoint(r) || OverlapArea(r, _pickRect) > 0f; }





        private static void Unstack(List<RouteNode> order, Dictionary<int, Rect> cards, List<Taken> bare, float w, float h, float safeTop)
        {
            foreach (RouteNode n in order)
            {
                if (!Blocks(cards[n.Id]) && Hits(cards, cards[n.Id], n.Id, -1).Count == 0) continue;
                float low = float.MaxValue;
                RouteNode other = null;
                Rect mine = new Rect(), theirs = new Rect();
                foreach (Rect r in Open(n, w, h, safeTop))
                {
                    List<int> hits = Hits(cards, r, n.Id, -1);
                    if (hits.Count > 1) continue;
                    float s = Cost(n, r, bare, w, h, safeTop) - Cost(n, cards[n.Id], bare, w, h, safeTop);
                    if (hits.Count == 0)
                    {
                        if (s < low) { low = s; mine = r; other = null; }
                        continue;
                    }
                    RouteNode k = order.Find(m => m.Id == hits[0]);
                    foreach (Rect q in Open(k, w, h, safeTop))
                    {
                        if (OverlapArea(q, r) > 0f || Hits(cards, q, n.Id, k.Id).Count > 0) continue;
                        float t = s + Cost(k, q, bare, w, h, safeTop) - Cost(k, cards[k.Id], bare, w, h, safeTop);
                        if (t < low) { low = t; mine = r; other = k; theirs = q; }
                    }
                }
                if (low >= float.MaxValue) continue;
                cards[n.Id] = mine;
                if (other != null) cards[other.Id] = theirs;
            }
        }


        private static List<int> Hits(Dictionary<int, Rect> cards, Rect r, int a, int b)
        {
            var list = new List<int>();
            foreach (KeyValuePair<int, Rect> kv in cards) if (kv.Key != a && kv.Key != b && OverlapArea(kv.Value, r) > 0f) list.Add(kv.Key);
            return list;
        }


        private static List<Rect> Open(RouteNode n, float w, float h, float safeTop)
        {
            Vector2 c = Map(Center(n));
            var list = Spots(c, CW(n), CardH(n), CardOff(n.Id));
            list.AddRange(FarSpots(c, CW(n), CardH(n), CardOff(n.Id), w, h, safeTop));

            if (_pickRect.width > 0f)
                foreach (float x in new[] { _pickRect.xMax + 4f, _pickRect.xMin - 4f - CW(n) })
                    foreach (float y in new[] { c.y - CardOff(n.Id) - CardH(n), c.y + CardOff(n.Id) })
                        if (x <= c.x + 48f && x + CW(n) >= c.x - 48f)
                            list.Add(new Rect(Even(x), Even(y), CW(n), CardH(n)));
            var inside = Rect.MinMaxRect(4f, safeTop, w - 4f, h - 4f);
            list.RemoveAll(r => Blocks(r) || OverlapArea(r, inside) < r.width * r.height - 0.5f);
            return list;
        }

        private static float Cost(RouteNode n, Rect r, List<Taken> bare, float w, float h, float safeTop)
        {
            return Prefer(r, Map(Center(n))) + Score(r, n.Id, bare, w, h, safeTop);
        }


        private static float CardOff(int id) { return id == _hereCard ? PulseOuter + 2f : RingR + CardGap; }





        private static List<Rect> Spots(Vector2 c, float cw, float ch, float off)
        {
            float above = c.y - off - ch, below = c.y + off;
            float[] xs = { c.x - cw / 2f, c.x - 24f, c.x - cw + 24f, c.x + 16f, c.x - 16f - cw };
            var list = new List<Rect>();
            for (int k = 0; k < xs.Length; k++)
                for (int side = 0; side < 2; side++)
                    list.Add(new Rect(Even(xs[k]), Even(side == 0 ? above : below), cw, ch));
            return list;
        }





        private static float Prefer(Rect r, Vector2 c)
        {
            float off = Mathf.Abs(r.center.x - c.x);
            float s = off < 4f ? 0f : (c.x > r.xMin && c.x < r.xMax) ? 300f : 600f;
            if (r.yMin > c.y) s += 1f;
            return s;
        }


        private static float Score(Rect r, int owner, List<Taken> taken, float w, float h, float safeTop)
        {
            float s = 0f;
            foreach (Taken t in taken) if (t.Owner < 0 || t.Owner != owner) s += OverlapArea(r, t.R) * t.Weight;
            var inside = Rect.MinMaxRect(4f, safeTop, w - 4f, h - 4f);
            s += (r.width * r.height - OverlapArea(r, inside)) * 20f;
            return s;
        }


        private static List<Rect> CenterSpots(RouteNode n, List<Taken> taken, float w, float h, float safeTop)
        {
            var list = new List<Rect>();
            List<Rect> spots = Spots(Map(Center(n)), CW(n), CardH(n), CardOff(n.Id));
            for (int i = 0; i < 2; i++) if (Score(spots[i], n.Id, taken, w, h, safeTop) <= 0f) list.Add(spots[i]);
            return list;
        }


        private static string Goods(RouteNode n)
        {
            string rest = GoodsCore(n);
            if (n.Done || n.EliteAffixes == null || n.EliteAffixes.Length == 0) return rest;
            var names = new List<string>();
            foreach (string a in n.EliteAffixes) { EliteAffixDef d = EliteAffixes.Of(a); if (d != null) names.Add(ModText.Of(d.Source, d.NameKey)); }
            string elite = Loc.T("nightrun.elite.route", string.Join(Loc.T("nightrun.elite.sep"), names.ToArray()));
            return rest == null ? elite : elite + "　" + rest;
        }

        private static string GoodsCore(RouteNode n)
        {

            string scout = RunSession.ScoutCardLine(n);
            if (scout != null) return _noScoutLine.Contains(n.Id) ? null : scout;
            if (!ShowGoods || n.Done) return null;

            if (n.Boxes != null)
            {
                int left = 0;
                foreach (List<BoxItem> box in n.Boxes) left += RunSession.XrayCount(box, true);
                return left > 0 ? Loc.TN("nightrun.run.xray_count", left, left) : null;
            }
            return n.Goods != null && !AllSearched(n) ? RoomGoods.Name(n.Goods) : null;
        }


        private static string LeftTag(RouteNode n) { return RunSession.LeftAny(n) ? Loc.T("nightrun.route.left_tag") : null; }

        private static float CardH(RouteNode n) { return CardHead + (Bare(n) ? 4f : CardBody) + (Goods(n) != null ? GoodsH : 0f); }


        private static readonly Dictionary<int, float> _cardW = new Dictionary<int, float>();

        private static float CW(RouteNode n) { float v; return n != null && _cardW.TryGetValue(n.Id, out v) ? v : CardW; }


        private static float SideW() { return Mathf.Max(30f, Mathf.Ceil(Ui.TextW(Loc.T("nightrun.route.side_branch"), 13f)) + 4f); }






        private static float CardWidth(Route route, RouteNode n, RulesConfig cfg, Func<RouteNode, string> kindName)
        {
            float title = Ui.TextW(kindName != null ? kindName(n) : "", 15f) + 16f + (GateTrip.On(route) && n.Id == GateTrip.SecurityRoomOf(route) ? PassBadgeW : 0f);
            float body;
            string reported = ReportedTag(n), wary = WaryTag(route, n), grudge = GrudgeTag(route, n);

            if (n.Done) body = Ui.TextW(SecurityLine(route, n) ?? Loc.T(n.Id == RouteNet.HereRoom(route) ? "nightrun.route.node_here" : "nightrun.route.node_done"), 14f) + (reported != null ? 6f + Ui.TextW(reported, 13f) : 0f) + (LeftTag(n) != null ? 6f + Ui.TextW(LeftTag(n), 13f) : 0f);
            else if (n.Kind == RoomKind.Stop) body = 0f;
            else if (n.Kind == RoomKind.Rest) body = Ui.TextW(Loc.T("nightrun.route.rest_heal", cfg.RestHeal), 14f);
            else
            {
                string loot = SecurityLine(route, n) ?? ZoneLoot(n);
                body = loot != null ? Ui.TextW(loot, 14f) + 6f : (n.Side ? SideW() : 0f) + SkullsW(n.Danger) + 4f;
                string alarm = AlarmTag(n);
                if (alarm != null) body += Ui.TextW(alarm, 13f);
                foreach (string tag in new[] { grudge, reported, wary, LeftTag(n) }) if (tag != null) body += (body > 0f ? 6f : 0f) + Ui.TextW(tag, 13f);
            }
            body += 8f + 34f + 8f;
            string goods = Goods(n);
            float g = goods != null ? Ui.TextW(goods, 13f) + 16f : 0f;
            return Even(Mathf.Ceil(Mathf.Max(CardW, Mathf.Max(title, Mathf.Max(body, g)))));
        }


        private static float SkullsW(int danger)
        {
            if (Art.Get("nr_icon_skull") == null) return 50f;
            return Ui.SkullsWidth(danger, 16f);
        }

        private static readonly List<string> _devFit = new List<string>();
        private static float _devFitWorst = -999f;


        private static void Fit(TextMeshProUGUI t, float x, Rect card, RouteNode n)
        {
            if (t == null) return;
            float right = x + t.GetPreferredValues(t.text).x;
            float room = card.xMax - 2f - right;
            if (room < 0f) _devFit.Add("#" + n.Id + "“" + t.text + "”伸出右框 " + Mathf.Ceil(-room));
            if (_devFitWorst < -998f || room < _devFitWorst) _devFitWorst = room;
        }


        public static string DevCardFit(out bool ok)
        {
            ok = _devFit.Count == 0;
            var parts = new List<string>();
            foreach (KeyValuePair<int, float> kv in _cardW) parts.Add("#" + kv.Key + " " + kv.Value);
            return "卡宽 " + string.Join("、", parts.ToArray()) + "；字离右框最近 " + Mathf.Round(_devFitWorst) + (ok ? "，都在框里" : "；!! " + string.Join("；", _devFit.ToArray()));
        }





        private static HashSet<int> Reachable(Route route)
        {
            var seen = new HashSet<int>();
            var queue = new Queue<int>();
            queue.Enqueue(route.Net ? RouteNet.EntryRef(Math.Max(0, route.Entry)) : -1);
            while (queue.Count > 0)
            {
                int at = queue.Dequeue();
                foreach (RouteEdge e in route.Edges)
                {
                    if (!route.Usable(e)) continue;
                    int next = e.A == at ? e.B : e.B == at ? e.A : -2;
                    if (next < 0 || seen.Contains(next)) continue;
                    seen.Add(next);
                    queue.Enqueue(next);
                }
            }
            return seen;
        }


        private static void Icon(RectTransform root, RouteNode n, float x, float y, bool dim)
        {
            RoomKind k = n.ShownKind;
            string name = k == RoomKind.Sneak ? "nr_icon_move" : k == RoomKind.Trade ? "nr_icon_trade"
                        : k == RoomKind.Clear ? "nr_icon_fire" : k == RoomKind.Fetch ? "nr_crate" : null;
            Color tint = dim ? new Color(0.55f, 0.53f, 0.56f) : Color.white;
            Sprite s = name != null ? Art.Get(name) : null;
            if (s != null)
            {
                bool crate = name == "nr_crate";
                Image img = Ui.Box(root, x, y + (crate ? 4f : 1f), crate ? 28f : 26f, crate ? 22f : 26f, tint);
                img.sprite = s;
                img.preserveAspect = true;
                return;
            }

            Color cc = dim ? RingOff : Ui.Ring;
            Ui.Box(root, x + 9f, y + 2f, 8f, 24f, cc);
            Ui.Box(root, x + 1f, y + 10f, 24f, 8f, cc);
        }


        public static readonly List<int> DevAlarmDrawn = new List<int>();

        private static readonly List<Rect> _devCards = new List<Rect>();


        private static readonly List<Rect> _lineRects = new List<Rect>();
        private static readonly List<string> _devOnLine = new List<string>();

        private static readonly HashSet<int> _noScoutLine = new HashSet<int>();

        private static bool OnLine(Rect r) { foreach (Rect lr in _lineRects) if (OverlapArea(r, lr) > 0f) return true; return false; }


        public static string DevCardsOnLine(out bool ok)
        {
            ok = _devOnLine.Count == 0;
            string dropped = _noScoutLine.Count > 0 ? "；不写人数那一行的卡 #" + string.Join("、#", new List<int>(_noScoutLine).ConvertAll(i => i.ToString()).ToArray()) : "";
            return (ok ? "卡片都不压线" : "压线的卡：" + string.Join("、", _devOnLine.ToArray())) + dropped;
        }


        public static string DevCards(float safeTop, out bool ok)
        {
            ok = true;
            var bad = new List<string>();
            for (int i = 0; i < _devCards.Count; i++)
            {
                if (_devCards[i].yMin < safeTop) bad.Add("第 " + i + " 张卡顶 " + _devCards[i].yMin + " 在提示条那一带");
                for (int j = i + 1; j < _devCards.Count; j++)
                    if (OverlapArea(_devCards[i], _devCards[j]) > 0f) bad.Add("第 " + i + "、" + j + " 张卡叠在一起");
            }
            ok = bad.Count == 0;
            return _devCards.Count + " 张卡片" + (ok ? "，互不相压，都在提示条那一带以下" : "：" + string.Join("；", bad.ToArray()));
        }



        public static readonly List<int> DevReportDrawn = new List<int>();
        public static readonly List<int> DevWaryDrawn = new List<int>();


        public static string GrudgeTag(Route route, RouteNode n)
        {
            return route != null && n != null && !n.Done && n.Id == route.GrudgeNode ? Loc.T("nightrun.perk.grudge_unit") : null;
        }

        public static string ReportedTag(RouteNode n)
        {
            return n != null && n.CartelReported ? Loc.T("nightrun.route.reported") : null;
        }






        public static string WaryTag(Route route, RouteNode n)
        {
            if (route == null || n == null || !route.AlarmRaised || n.Done || n.Memory != null || !Alarms.Eligible(route, n)) return null;
            return Loc.T("nightrun.route.wary");
        }

        public static string AlarmTag(RouteNode n)
        {
            if (n == null || n.Alarm == null) return null;
            return n.Alarm.State == AlarmState.Cut ? Loc.T("nightrun.route.alarm_cut") : n.Alarm.State == AlarmState.Rung ? Loc.T("nightrun.route.alarm_rung") : Loc.T("nightrun.route.alarm");
        }


        private static bool AllSearched(RouteNode n)
        {
            if (n.Memory == null || n.Layout == null || n.Layout.Map == null) return false;
            int boxes = 0;
            foreach (string row in n.Layout.Map)
                foreach (char ch in row) if (ch == 'C' || ch == 'M') boxes++;
            int done = 0;
            foreach (int id in n.Memory.SearchedContainers) if (id < boxes) done++;
            return boxes > 0 && done >= boxes;
        }


        private static TextMeshProUGUI T(Transform parent, float x, float y, float w, float h, float size, TextAlignmentOptions align, Color color, string text)
        {
            TextMeshProUGUI t = Ui.Text(parent, x, y, w, h, size, align, color, text);
            t.enableWordWrapping = false;
            return t;
        }
    }





    internal class SpriteButton : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Graphic Tint;
        public Color TintNormal, TintHover;
        public Action OnClick;

        public Action<bool> OnHover;
        private static float _lastClick = -1f;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
            if (BattleView.BlockClick("路线图节点")) return;
            float now = Time.unscaledTime;
            if (now - _lastClick < 0.25f) return;
            _lastClick = now;
            Action a = OnClick;

            ProbeLog.Try("路线图点击记录", () => ProbeLog.Line("[点] 路线图 " + (transform.parent != null ? transform.parent.name + "/" : "") + name
                + (a == null ? "（没接动作）" : "") + "，屏幕 " + (eventData != null ? eventData.position.ToString() : "?")));
            if (a == null) return;
            NightSfx.Press(true);
            ModHelper.Delay(NightRunMod.Id, 0.02f, () =>
            {
                ProbeLog.Try("节点", a);
                ProbeLog.Flush();
            });
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Tint != null) Tint.color = TintHover;
            if (OnClick != null) NightSfx.Hover(transform);
            if (OnHover != null) ProbeLog.Try("路线图悬停", () => OnHover(true));
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (Tint != null) Tint.color = TintNormal;
            NightSfx.HoverEnd();
            if (OnHover != null) ProbeLog.Try("路线图移开", () => OnHover(false));
        }
    }





    internal sealed class RoutePanner : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        public void OnBeginDrag(PointerEventData e) { }
        public void OnEndDrag(PointerEventData e) { }

        public void OnDrag(PointerEventData e)
        {
            if (!RouteMap.Pannable || e.button == PointerEventData.InputButton.Right) return;
            Vector2 a, b;
            if (!RouteMap.ScreenToView(e.position - e.delta, e.pressEventCamera, out a) || !RouteMap.ScreenToView(e.position, e.pressEventCamera, out b)) return;
            RouteMap.PanBy(b.x - a.x, b.y - a.y);
        }

        public void OnScroll(PointerEventData e)
        {
            if (!RouteMap.Pannable || e.scrollDelta.y == 0f) return;
            Vector2 v;
            if (!RouteMap.ScreenToView(e.position, e.enterEventCamera, out v)) return;

            float now = Time.unscaledTime;
            _wheelTo = v;
            if (_wheel != 0f && now - _wheelAt < 0.5f) { _wheel += e.scrollDelta.y; return; }
            _wheel = e.scrollDelta.y;
            _wheelAt = now;
            ModHelper.Delay(NightRunMod.Id, 0.02f, () => ProbeLog.Try("路线图滚轮缩放", () =>
            {
                float steps = _wheel;
                _wheel = 0f;
                RouteMap.ZoomAt(_wheelTo, steps);
            }));
        }

        private static float _wheel, _wheelAt;
        private static Vector2 _wheelTo;
    }
}
