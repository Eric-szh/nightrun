using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{












    internal static partial class RouteMap
    {






        private static readonly Color DotFill = new Color(132 / 255f, 186 / 255f, 81 / 255f), DotFar = new Color(95 / 255f, 140 / 255f, 60 / 255f);


        private const float DotR = 14f, DotEdge = 2f;

        internal const float PulseOuter = DotR + DotEdge + 16f;

        private const float WalkSpeed = 600f, WalkMin = 0.5f, WalkMax = 1.4f, ArrivePause = 0.15f;
        private const float PulsePeriod = 1.4f;

        private static RectTransform _dot;
        private static RectTransform _pulseA, _pulseB;
        private static readonly Dictionary<RouteEdge, Vector2[]> _artPaths = new Dictionary<RouteEdge, Vector2[]>();
        private static Vector2 _entryArt;
        private static Route _drawnRoute;


        private static bool _walking;

        private static Action<RouteNode> _enterFn;
        private static List<Vector2> _walkArt;
        private static float _walkStart, _walkDur;
        private static int _walkToken;
        private static string _devWalk = "";

        internal static bool Walking { get { return _walking; } }
        internal static string DevWalk { get { return _devWalk; } }


        internal static bool DevDotAt(out Vector2 at)
        {
            at = Vector2.zero;
            if (_dot == null) return false;
            at = new Vector2(_dot.anchoredPosition.x, -_dot.anchoredPosition.y);
            return true;
        }


        private static void RememberArt(Route route, List<Path> paths, Vector2 entryArt)
        {
            _artPaths.Clear();
            foreach (Path p in paths)
                if (p.Edge != null) _artPaths[p.Edge] = (Vector2[])p.Points.Clone();
            _entryArt = entryArt;
            _drawnRoute = route;
        }





        private static void Walk(Route route, RouteNode n, Action<RouteNode> onEnter)
        {
            if (_walking) { ProbeLog.Line("[路线] 圆点还在走，不理这次点 #" + n.Id); return; }
            if (RunSession.AmbushBusy) { ProbeLog.Line("[路线] 截住了、正要进过道房，不理这次点 #" + n.Id); return; }
            if (route.RubbleGate(n) != null || RouteNet.HereRoom(route) == n.Id) { onEnter(n); return; }
            RunSession.MovePlan plan = RunSession.PlanMove(n.Id);
            List<int> stations = plan != null ? plan.Move.Path : RouteNet.Path(route, RouteNet.Here(route), n.Id);
            if (plan != null && plan.Roll.Stop >= 0) { WalkToAmbush(route, stations, plan.Roll.Stop); return; }

            RouteNode dest = plan != null && plan.To >= 0 && plan.To < route.Nodes.Count ? route.Nodes[plan.To] : n;
            List<Vector2> line = ArtLine(route, stations);
            if (line == null || line.Count < 2 || _dot == null) { onEnter(dest); return; }
            StartWalk(route, line, "#" + dest.Id, () => onEnter(dest));
        }


        private static void WalkExit(Route route, int j)
        {
            if (_walking) { ProbeLog.Line("[路线] 圆点还在走，不理这次点撤离点 " + j); return; }
            if (RunSession.AmbushBusy) { ProbeLog.Line("[路线] 截住了、正要进过道房，不理这次点撤离点 " + j); return; }
            RunSession.MovePlan plan = RunSession.PlanMove(RouteNet.ExitRef(j));
            NetMove mv = plan != null ? plan.Move : RouteNet.ExitMove(route, j, RunSession.Config);
            if (plan != null && plan.Roll.Stop >= 0) { WalkToAmbush(route, mv.Path, plan.Roll.Stop); return; }
            if (plan != null && plan.To >= 0 && _enterFn != null)
            {

                RouteNode dest = route.Nodes[plan.To];
                List<Vector2> toRoom = ArtLine(route, mv.Path);
                if (toRoom == null || toRoom.Count < 2 || _dot == null) { _enterFn(dest); return; }
                StartWalk(route, toRoom, "#" + dest.Id, () => _enterFn(dest));
                return;
            }
            List<Vector2> line = ArtLine(route, mv.Path);
            if (line == null || line.Count < 2 || _dot == null) { RunSession.ExitFromMapNow(j); return; }
            StartWalk(route, line, "撤离点 " + j, () => RunSession.ExitFromMapNow(j));
        }




        private static Vector2? _haltArt;
        private static Route _haltRoute;
        private static float _flashStart = -10f;
        private static RectTransform _dotRed;

        private const float FlashTime = 0.9f, FlashStep = 0.15f;


        private static Color DotRed { get { return Ui.Bad; } }


        private static void WalkToAmbush(Route route, List<int> stations, int stop)
        {
            List<Vector2> full = stations != null && stop + 2 <= stations.Count ? ArtLine(route, stations.GetRange(0, stop + 2)) : null;
            if (full == null || full.Count < 2 || _dot == null) { RunSession.AmbushArrived(); return; }
            float before = 0f;
            if (stop > 0)
            {
                List<Vector2> head = ArtLine(route, stations.GetRange(0, stop + 1));
                if (head != null) before = Length(head);
            }
            float total = Length(full);
            List<Vector2> cut = Cut(full, before + (total - before) / 2f);
            StartWalk(route, cut, "第 " + stop + " 段一半（截住）", RunSession.AmbushArrived);
        }

        private static float Length(List<Vector2> line)
        {
            float len = 0f;
            for (int i = 0; i + 1 < line.Count; i++) len += Vector2.Distance(line[i], line[i + 1]);
            return len;
        }


        private static List<Vector2> Cut(List<Vector2> line, float dist)
        {
            var res = new List<Vector2> { line[0] };
            float left = dist;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                float d = Vector2.Distance(line[i], line[i + 1]);
                if (left <= d) { res.Add(Vector2.Lerp(line[i], line[i + 1], d > 0f ? left / d : 1f)); return res; }
                res.Add(line[i + 1]);
                left -= d;
            }
            return res;
        }


        private static Vector2? SegMid(Route route, int a, int b)
        {
            List<Vector2> seg = ArtLine(route, new List<int> { a, b });
            if (seg == null || seg.Count < 2) return null;
            return Along(seg, 0.5f);
        }




        internal static void Halt(Route route, int a, int b)
        {
            _haltArt = SegMid(route, a, b);
            _haltRoute = route;
            _flashStart = Time.unscaledTime;
            NightSfx.Mine("伏击", "fx_spotted");
            if (_dot != null && _haltArt.HasValue && _drawnRoute == route) Place(_dot, Map(_haltArt.Value));
            ProbeLog.Line("[路线] 圆点停在 " + RunSession.NetName(a) + "—" + RunSession.NetName(b) + " 正中" + (_haltArt.HasValue ? "（" + Mathf.Round(Map(_haltArt.Value).x) + "," + Mathf.Round(Map(_haltArt.Value).y) + "）" : "（找不到这段线，点不挪）") + "，红闪");
        }


        internal static void ClearHalt() { _haltArt = null; _haltRoute = null; _flashStart = -10f; }


        internal static bool DevHalt(Route route, int a, int b, out Vector2 mid)
        {
            mid = Vector2.zero;
            Vector2? m = SegMid(route, a, b);
            if (m.HasValue) mid = new Vector2(Even(Map(m.Value).x), Even(Map(m.Value).y));
            return _haltArt.HasValue && _haltRoute == route;
        }


        internal static bool DevDotRed { get { return _dotRed != null && _haltArt.HasValue; } }


        internal static bool DevWalkTo(Route route, int id, Action<RouteNode> onEnter)
        {
            if (id < 0 || id >= route.Nodes.Count || RouteNet.Path(route, RouteNet.Here(route), id) == null) return false;
            Walk(route, route.Nodes[id], onEnter);
            return true;
        }

        private static void StartWalk(Route route, List<Vector2> line, string toName, Action arrive)
        {
            float len = 0f;
            for (int i = 0; i + 1 < line.Count; i++) len += Vector2.Distance(Map(line[i]), Map(line[i + 1]));
            _walkArt = line;
            _walkDur = Mathf.Clamp(len / WalkSpeed, WalkMin, WalkMax);
            _walkStart = Time.unscaledTime;
            _walking = true;
            int token = ++_walkToken;
            _devWalk = "从 " + RunSession.NetName(RouteNet.Here(route)) + " 走到 " + toName + "：折线 " + line.Count + " 点，长 " + Mathf.Round(len) + "，用时 " + _walkDur.ToString("0.00") + " 秒";
            ProbeLog.Line("[路线] 圆点" + _devWalk);
            ModHelper.Delay(NightRunMod.Id, _walkDur + ArrivePause, () =>
            {
                if (token != _walkToken || !_walking) return;
                _walking = false;
                if (!RouteView.IsOpen || _drawnRoute != route) { ProbeLog.Line("[路线] 圆点走到时路线图已经关了，不进 " + toName); return; }
                ProbeLog.Try("走到了", arrive);
                ProbeLog.Flush();
            });
        }


        internal static int DevWalkFar(Route route, Action<RouteNode> onEnter)
        {
            RouteNode best = null; float bestLen = -1f;
            foreach (RouteNode n in route.Nodes)
            {
                if (n.Done || route.RubbleGate(n) != null) continue;
                List<Vector2> line = ArtLine(route, RouteNet.Path(route, RouteNet.Here(route), n.Id));
                if (line == null) continue;
                float len = 0f;
                for (int i = 0; i + 1 < line.Count; i++) len += Vector2.Distance(line[i], line[i + 1]);
                if (len > bestLen) { bestLen = len; best = n; }
            }
            if (best == null) return -1;
            Walk(route, best, onEnter);
            return best.Id;
        }


        internal static bool DevWalkExit(Route route, int j)
        {
            if (RouteNet.ExitMove(route, j, RunSession.Config).Path == null) return false;
            WalkExit(route, j);
            return true;
        }


        internal static void StopWalk() { _walking = false; _walkToken++; ClearHalt(); }





        private static List<Vector2> ArtLine(Route route, List<int> stations)
        {
            if (stations == null || stations.Count < 2) return null;
            var line = new List<Vector2>();
            for (int k = 0; k + 1 < stations.Count; k++)
            {
                int a = RouteNet.ArtRef(route, stations[k]), b = RouteNet.ArtRef(route, stations[k + 1]);
                RouteEdge pick = null;
                foreach (RouteEdge e in route.Edges)
                {
                    if (!((e.A == a && e.B == b) || (e.A == b && e.B == a))) continue;
                    bool good = route.Usable(e) && (e.Kind != EdgeKind.Rubble || e.Cleared);
                    if (pick == null || good) pick = e;
                    if (good) break;
                }
                Vector2[] pts;
                if (pick == null || !_artPaths.TryGetValue(pick, out pts) || pts == null || pts.Length < 2) return null;
                bool forward = pick.A == a;
                for (int i = 0; i < pts.Length; i++)
                {
                    Vector2 v = forward ? pts[i] : pts[pts.Length - 1 - i];
                    if (line.Count > 0 && (line[line.Count - 1] - v).sqrMagnitude < 0.01f) continue;
                    line.Add(v);
                }
            }
            return line;
        }


        private static void DrawDot(RectTransform root, Route route)
        {
            _pulseA = _pulseB = null;
            Vector2 art;
            int hereRoom = RouteNet.HereRoom(route);
            if (_haltArt.HasValue && _haltRoute == route) art = _haltArt.Value;
            else if (hereRoom >= 0 && hereRoom < route.Nodes.Count) art = Center(route.Nodes[hereRoom]);
            else art = _entryArt;
            Color fill = DotFill, edge = Outline;


            _pulseA = Ring(root, "dot_pulse_a", DotR + DotEdge + 8f, fill);
            _pulseB = Ring(root, "dot_pulse_b", PulseOuter, DotFar);
            _dot = Ui.Rect(root, "nightrun_dot", 0f, 0f, 0f, 0f);
            Ui.Disc(_dot, 0f, 0f, DotR + DotEdge, edge);
            Ui.Disc(_dot, 0f, 0f, DotR, fill);
            Ui.Box(_dot, -6f, -8f, 4f, 4f, Ui.Ring);

            _dotRed = Ui.Rect(_dot, "nightrun_dot_red", 0f, 0f, 0f, 0f);
            Ui.Disc(_dotRed, 0f, 0f, DotR, DotRed);
            Ui.Box(_dotRed, -6f, -8f, 4f, 4f, Ui.Ring);
            _dotRed.gameObject.SetActive(false);
            Place(_dot, Map(art));
            _dot.gameObject.AddComponent<RouteDotMover>();
        }


        private static RectTransform Ring(RectTransform root, string name, float r, Color color)
        {
            RectTransform rt = Ui.Rect(root, name, 0f, 0f, 0f, 0f);
            const float px = 2f;
            int n = Mathf.RoundToInt(r / px), m = n - 2;
            for (int j = -n; j < n; j++)
            {
                float yc = j + 0.5f;
                int ho = Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0f, n * n - yc * yc)));
                int hi = Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0f, m * m - yc * yc)));
                if (ho <= 0) continue;
                if (hi <= 0) { Ui.Box(rt, -ho * px, j * px, 2f * ho * px, px, color); continue; }
                Ui.Box(rt, -ho * px, j * px, (ho - hi) * px, px, color);
                Ui.Box(rt, hi * px, j * px, (ho - hi) * px, px, color);
            }
            rt.gameObject.SetActive(false);
            return rt;
        }

        private static void Place(RectTransform rt, Vector2 design)
        {
            if (rt != null) rt.anchoredPosition = new Vector2(Even(design.x), -Even(design.y));
        }


        private static Vector2 Along(List<Vector2> line, float f)
        {
            float total = 0f;
            for (int i = 0; i + 1 < line.Count; i++) total += Vector2.Distance(line[i], line[i + 1]);
            float want = Mathf.Clamp01(f) * total;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                float d = Vector2.Distance(line[i], line[i + 1]);
                if (want <= d || i + 2 == line.Count) return Vector2.Lerp(line[i], line[i + 1], d > 0f ? Mathf.Clamp01(want / d) : 1f);
                want -= d;
            }
            return line[line.Count - 1];
        }


        internal static void TickDot()
        {
            if (_dot == null) return;
            if (_dotRed != null)
            {
                bool halted = !_walking && _haltArt.HasValue;
                float since = Time.unscaledTime - _flashStart;
                bool on = halted && (since >= FlashTime || Mathf.FloorToInt(since / FlashStep) % 2 == 0);
                if (_dotRed.gameObject.activeSelf != on) _dotRed.gameObject.SetActive(on);
                if (halted)
                {

                    if (_pulseA != null) _pulseA.gameObject.SetActive(false);
                    if (_pulseB != null) _pulseB.gameObject.SetActive(false);
                    return;
                }
            }
            if (_walking && _walkArt != null)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - _walkStart) / _walkDur);
                Place(_dot, Map(Along(_walkArt, t * t * (3f - 2f * t))));
                if (_pulseA != null) _pulseA.gameObject.SetActive(false);
                if (_pulseB != null) _pulseB.gameObject.SetActive(false);
                return;
            }
            if (_pulseA != null && _pulseB != null)
            {

                float ph = Mathf.Repeat(Time.unscaledTime, PulsePeriod) / PulsePeriod;
                Vector2 at = _dot.anchoredPosition;
                _pulseA.anchoredPosition = at; _pulseB.anchoredPosition = at;
                _pulseA.gameObject.SetActive(ph < 0.12f);
                _pulseB.gameObject.SetActive(ph >= 0.12f && ph < 0.24f);
            }
        }
    }


    internal sealed class RouteBlinker : MonoBehaviour
    {
        internal GameObject Lit, Dim;
        internal float Period;
        private void Update()
        {
            bool on = Mathf.Repeat(Time.unscaledTime, Period) < Period / 2f;
            if (Lit != null && Lit.activeSelf != on) Lit.SetActive(on);
            if (Dim != null && Dim.activeSelf == on) Dim.SetActive(!on);
        }
    }


    internal sealed class RouteDotMover : MonoBehaviour
    {
        private void Update() { RouteMap.TickDot(); }
    }
}
