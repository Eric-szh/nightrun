using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{





    internal static partial class BattleView
    {
        private const float StrikeAfter = 0.15f;
        private const float DoubleWithin = 0.25f;


        private sealed class StrikeAsk
        {
            internal int Me, Him, Hand;
            internal Vector3 Eye;
            internal StrikeCamera Camera;
            internal bool High { get { return Camera == StrikeCamera.High; } }
            internal bool Side { get { return Camera == StrikeCamera.Side; } }
            internal bool Shoulder { get { return Camera == StrikeCamera.Shoulder; } }
            internal bool Runs;
            internal bool ByAct;
            internal bool Above;

            internal bool Aims { get { return Shoulder || Above; } }
            internal List<AimRing>[] Aimed;
            internal Rect[] Rooms;

            internal readonly List<Aimed> Hands = new List<Aimed>();

            internal readonly List<AimRing> Rings = new List<AimRing>();

            internal void Add(int target, List<AimRing> rings)
            {
                if (rings.Count == 0) return;
                Hands.Add(new Aimed { Target = target, From = Rings.Count, Rings = rings });
                Rings.AddRange(rings);
            }


            internal readonly List<KeyValuePair<int, int>> ByHand = new List<KeyValuePair<int, int>>();


            internal List<int> Who()
            {
                var who = new List<int> { Him };
                foreach (AimRing r in Rings) if (!who.Contains(r.TargetId)) who.Add(r.TargetId);
                foreach (KeyValuePair<int, int> h in ByHand) if (!who.Contains(h.Value)) who.Add(h.Value);
                return who;
            }
        }

        private sealed class Aimed { internal int Target, From; internal List<AimRing> Rings; }

        private static StrikeView _strike;

        private const float SweepGap = 0.17f, SweepAfter = 0.65f;


        private static float ShotGap { get { return _strike != null ? _strike.Gap : ShotPath.BurstGap; } }

        private static StrikeAsk _strikeAsk;
        private static MovePick _strikePick;
        private static float _talkClock;
        private static bool _unwarmed;

        private static int _strikeEnd = -1;

        private static Vector3 Foot(Pos c) { return FootAt(c.X, c.Y); }

        private static Vector3 BodyFoot(Pos c) { double x, y; _b.BodyCenter(c, out x, out y); return FootAt(x, y); }
        private static Vector3 FootAt(double x, double y) { return new Vector3((float)x + 0.5f, 0f, -(float)y - 0.5f); }


        internal static bool InShoulder { get { return _strike != null; } }


        internal static bool Resting { get { return !_playing && _strike == null && _strikeAsk == null; } }


        private static void StrikeDecide()
        {
            _strikeAsk = AskStrike();
            _unwarmed = true;
            if (_strike != null && !_playing) _strike.Take(_strikeAsk);
        }


        private static bool StrikeComing { get { return _strikeAsk != null && !FastNow && (_strike == null || !_strike.Tells); } }


        private static void StrikeRefresh() { NextFrame(AnswerLate); }

        private static readonly Action AnswerLate = () => { if (_b != null && _window != null) { RunPicked(); StrikeFrame(); WarmAsk(); } _unwarmed = false; };


        private static void StrikeFrame()
        {
            if (_strikeAsk == null) return;
            _strikePick = _strike == null || _strike.Leaving || _strike.Waits ? PickMove(_strikeAsk) : _strike.Pick;
            _strikeAsk = _strikePick.Move.Frames(_strikeAsk);
        }


        internal static void StrikeTick(float dt)
        {
            bool warming = _turnsLeft > 0;
            WarmTick();
            if (_foeSig != null && !FoeStripOn()) ClearFoeStrip();
            if (_strike == null)
            {
                if (_strikeAsk == null || _playing || _b == null || _window == null) { _talkClock = 0f; return; }
                if (_talk != null && (_talkClock += dt) < TalkWait) return;
                if (FastNow || _zoomAnim || _px != _tpx || _py != _tpy) return;
                if (Redrawing) return;
                if (_unwarmed || warming || _turnsLeft > 0) return;
                StrikeOpen(_strikeAsk, _strikePick);
            }
            else if (_strike.Waits && !_playing && !_unwarmed && !warming && _turnsLeft == 0) _strike.Switch(_strikeAsk, _strikePick);
            _strike.Tick(dt);
        }

        private static void StrikeOpen(StrikeAsk ask, MovePick pick)
        {
            _strike = new StrikeView(ask, pick);
            _hoverX = _hoverY = -1;
            DropAllCards();
            StrikePoints();
        }


        private static void StrikeDrop()
        {
            _strikeAsk = null;
            _runAt = -1;
            _talk = null;
            if (_strike != null) _strike.Drop();
        }


        private static void StrikeBegin()
        {
            _strikeEnd = _runAt = -1;
            if (_talk != null) { if (!BattleTalks.Waiting(_b)) TalkOver(); return; }

            if (_strike != null && _strike.JustOpened) { _strike.Leave(0f); _strike.Drop(); }
            if (_strike == null)
            {
                RunBegin();
                if (_strikeEnd >= 0) Struck(_runPick);
                return;
            }
            _strike.SwitchNow();
            if (_strike.Still) _strike.Rest(2);
            for (int i = 0; i < _queue.Count && _strikeEnd < 0; i++) if (_queue[i].UnitId == _strike.Me) _strikeEnd = _order.StrikeEnd(i);
            if (_strikeEnd < 0 && _strike.ByAct) _strikeEnd = _order.ActEnd();
            if (_strikeEnd >= 0) Struck(_strike.Pick);
            for (int i = 0; i <= _strikeEnd; i++) if (_queue[i].Type == EventType.StrayHit) _strike.Include(_queue[i].TargetId);
            if (_strikeEnd < 0 && PendingTarget() == null) _strike.Leave(0f);
        }


        private static bool StrikeHolds()
        {
            if (_strike == null || !_strike.Alive) return false;
            if (_strike.Leaving) return true;
            if (_strikeEnd < 0) return false;
            if (FastNow) _strike.Settle();
            if (_strike.OffBalance && _queueAt < _queue.Count && _queue[_queueAt].UnitId == _strike.Me) return true;
            return _runAt >= 0 ? RunHolds() : !_strike.Still;
        }


        private static bool StrikeOver()
        {
            if (_strike == null || !_strike.Alive || _strikeEnd < 0 || _queueAt <= _strikeEnd) return false;
            if (_timed.Count == 0 && !_strike.Dodging) _strike.Leave(_strike.After);
            return true;
        }


        private static bool StrikeBadge(Pos at, float w, float h, ref float x, ref float y) { return _strike != null && _strike.PlaceBadge(at, w, h, ref x, ref y); }

        private sealed class StrikeClicks : MonoBehaviour, IPointerClickHandler
        {
            public void OnPointerClick(PointerEventData e)
            {
                if (BlockClick("肩后画面")) return;
                ProbeLog.Try("肩后点击", () => { if (e.button == PointerEventData.InputButton.Right) Cancel(); else if (e.button == PointerEventData.InputButton.Left) Confirm(); });
            }
        }

        private sealed partial class StrikeView
        {
            private enum Stage { In, Hold, Turn, Out }

            private const float AimLow = 2f;
            private const float RingMost = 112f, GapMost = 84f;
            private const float MissAfter = 0.4f;
            private const float Shutter = 0.68f;
            private const float ArmTurn = 26f, TurnMost = 46f;
            private const float NearCell = 44f;
            private float BarrelUp { get { return _nearShot.Up; } }
            private const float Tall = BoardScene.BodyScale;
            private static readonly Color Ink = StrikeInk.Dark, White = new Color32(250, 248, 238, 255);


            private sealed class Bullet { internal ShotPath Path; internal StrikePen Pen; internal Color[] Tints; internal float Age; internal bool Cut, Heavy; }
            private sealed class Word { internal TMPro.TextMeshProUGUI T; internal Vector2 At; internal float Age; internal Action Board; }

            private readonly BoardScene _scene;
            private readonly RectTransform _pane, _layer;
            private readonly CanvasGroup _group;
            private readonly StrikeInk _ink, _fire;
            private readonly List<RawImage> _fills = new List<RawImage>();
            private readonly RectTransform _fillLayer;
            private readonly NearSheet _gunSheet, _near, _handSheet;
            private readonly float _wide;
            private readonly int _sw, _sh;
            private readonly List<Action> _later = new List<Action>();

            private MovePick _pick;
            private StrikeMove _move { get { return _pick.Move; } }
            private StrikeAsk _ask, _next;
            private bool _told;
            private float _dim;
            private Stage _stage;
            private float _t, _leaveIn = -1f;
            private Shot3D _from, _hold, _now;
            private NearFigure.Shot _nearShot;
            private readonly Dictionary<Pos, float> _faint = new Dictionary<Pos, float>();
            private readonly Dictionary<Pos, bool> _inFront = new Dictionary<Pos, bool>(), _wasInFront = new Dictionary<Pos, bool>();

            private float _hud, _ringR = -1f, _sightAge, _paintAge;
            private bool _sightLate;
            private int _rest;
            private StrikeSight _sight;
            private readonly List<int> _also = new List<int>();
            private readonly List<TMPro.TextMeshProUGUI> _tags = new List<TMPro.TextMeshProUGUI>();
            private int _dodger = -1;
            private float _pan, _panSpeed;

            private float _fireAt = -1f, _lastShot, _back = -1f, _push = -1f, _turned;
            private readonly List<Bullet> _bullets = new List<Bullet>(), _others = new List<Bullet>();
            private readonly Dictionary<string, Vector3> _spots = new Dictionary<string, Vector3>();
            private readonly List<Word> _words = new List<Word>();
            private readonly Dictionary<int, int> _rows = new Dictionary<int, int>();
            private int _shots; private float _flash = 1f, _flashBig = 1f, _shake;
            private readonly MuzzlePen _muzzleFire;
            private readonly Dictionary<int, KeyValuePair<RectTransform, string>> _heads = new Dictionary<int, KeyValuePair<RectTransform, string>>();

            internal int Me { get { return _ask.Me; } }

            internal void Rest(int frames) { _rest = frames; }

            internal static float YawOf(StrikeAsk ask)
            {
                if (ask.Side) return StrikeShots.SideYaw(StrikeShots.Facing(ask.Eye, Foot(PosOf(ask.Him))), yaw => Blocked(ask, yaw));
                if (!ask.High) return StrikeShots.Shoulder(ask.Eye, HimAt(ask), 1f).Yaw;
                if (ask.Above) return StrikeShots.AboveYaw(ask.Eye, Foot(PosOf(ask.Him)));
                List<int> who = ask.Who();
                return StrikeShots.Between(StrikeShots.Facing(ask.Eye, Foot(PosOf(who[0]))), StrikeShots.Facing(ask.Eye, Foot(PosOf(who[who.Count - 1]))));
            }
            internal bool Alive { get { return _scene.Pane != null; } }
            internal bool Still { get { return _stage == Stage.Hold && _next == null && !Zooming; } }

            internal bool Tells { get { return _told && _next == null; } }
            internal bool Waits { get { return _next != null; } }
            internal MovePick Pick { get { return _pick; } }

            internal void Swings(float yaw, out float lo, out float hi) { float to = _now.Yaw + Mathf.DeltaAngle(_now.Yaw, yaw); lo = Mathf.Min(_now.Yaw, to); hi = Mathf.Max(_now.Yaw, to); }
            internal bool JustOpened { get { return _stage == Stage.In && _t < DoubleWithin; } }
            internal bool ByAct { get { return _ask.ByAct; } }
            private float InFor { get { return _move.InFor(_ask, _hold.Yaw); } }
            private float TurnFor { get { return _move.TurnFor(_from.Yaw, _hold.Yaw); } }
            private float OutFor { get { return _move.OutFor(_from.Yaw); } }
            private bool Sweeps { get { return _ask.Aims && _ask.Who().Count > 1; } }
            internal float Gap { get { return Sweeps ? SweepGap : ShotPath.BurstGap; } }
            internal float After { get { return Sweeps ? SweepAfter : _ask.Side && _dodger != _ask.Him ? SideAfter : _bullets.Exists(b => b.Path.Miss) ? MissAfter : StrikeAfter; } }

            private float Next { get { return Ease((_lastShot - Gap + ShotPath.BurstGap) / ShotPath.BurstGap); } }

            internal bool OffBalance { get { return _dodger == _ask.Me && Dodging; } }

            internal bool Dodging { get { RectTransform r; return _uObj.TryGetValue(_dodger, out r) && r != null && r.GetComponent<DodgeStep>() != null; } }
            internal bool Leaving { get { return _stage == Stage.Out; } }

            internal bool Shouldering { get { return _ask.Aims && _stage != Stage.Out && _leaveIn < 0f; } }

            internal bool Picking { get { return _ask.Aims && !_ask.ByAct && (_stage == Stage.Hold || _stage == Stage.Turn) && _fireAt < 0f && _leaveIn < 0f; } }

            internal StrikeView(StrikeAsk ask, MovePick pick)
            {
                _ask = ask;
                _pick = pick;
                _sw = Screen.width; _sh = Screen.height;
                _scene = new BoardScene();
                RectTransform pane = _pane = _scene.Pane;
                Ui.Cover(pane.GetComponent<RawImage>());
                pane.gameObject.AddComponent<StrikeClicks>();
                _group = pane.gameObject.AddComponent<CanvasGroup>();
                float k = pane.sizeDelta.y / 270f;
                _wide = pane.sizeDelta.x / k;
                _layer = Ui.Rect(pane, "strike", 0f, 0f, _wide, 270f);
                _layer.anchorMin = _layer.anchorMax = _layer.pivot = new Vector2(0.5f, 0.5f);
                _layer.anchoredPosition = Vector2.zero;
                _layer.localScale = new Vector3(k, k, 1f);
                _fillLayer = Centered("fills");
                _ink = Centered("ink").gameObject.AddComponent<StrikeInk>();
                _gunSheet = Centered("gun").gameObject.AddComponent<NearSheet>();
                _near = Centered("near").gameObject.AddComponent<NearSheet>();
                _handSheet = Centered("hand").gameObject.AddComponent<NearSheet>();
                _fire = Centered("fire").gameObject.AddComponent<StrikeInk>();
                foreach (Graphic g in new Graphic[] { _ink, _gunSheet, _near, _handSheet, _fire }) g.raycastTarget = false;
                _gunSheet.enabled = _near.enabled = _handSheet.enabled = false;

                _scene.Shows = (c, prop) => c == MyCell && _near.enabled ? 0f : Behind(c, prop) ? 1f - _now.Solid : _faint.ContainsKey(c) ? Mathf.Lerp(1f, 0.4f, _now.Solid) : 1f;
                _scene.Grows = Grows;
                _scene.Glass = Glass;
                _scene.SeeThrough = () => _ask.Rooms != null;
                _scene.Crouches = Crouches;
                _scene.Stands = (c, walks) => Stands(c, walks);
                _scene.Mark = MarkOf;
                _scene.Also = Flying;
                _muzzleFire = new MuzzlePen(_fire);
                Aim();
                _now = _from = _scene.Board;
                if (_ask.Shoulder) _nearShot = NearOf(_ask.Me, _ask.Hand);
            }

            private RectTransform Centered(string name)
            {
                RectTransform r = Ui.Rect(_layer, name, 0f, 0f, _wide, 270f);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
                r.anchoredPosition = Vector2.zero;
                return r;
            }

            private Pos MyCell { get { return PosOf(_ask.Me); } }
            private Vector3 HimFoot { get { return _ask.Side ? FootOf(_ask.Him) : HimAt(_ask); } }
            private static Vector3 HimAt(StrikeAsk ask) { return BodyFoot(PosOf(ask.Him)); }
            private static bool Beside(Pos a, Pos b) { return a != b && Math.Abs(a.X - b.X) <= 1 && Math.Abs(a.Y - b.Y) <= 1; }


            private bool Behind(Pos c, bool prop)
            {
                if (_ask.Rooms != null) return InTheWay(c, prop);
                return Behind(_hold, c) || (_stage == Stage.Turn || _stage == Stage.Out) && c != MyCell && Behind(_now, c);
            }

            private bool Behind(Shot3D s, Pos c) { return _ask.Side ? s.Project(Foot(c)).z < SideClear : _ask.Shoulder && s.Far(Foot(c)) < s.Far(_ask.Eye) - 0.4f; }


            internal bool Hides(Pos c, bool prop) { return _now.Solid > 0.5f && Behind(c, prop); }


            private bool Around(Pos c)
            {
                if (!_ask.Shoulder || !Beside(c, MyCell) || Shields(c)) return false;
                float yaw = _hold.Yaw * Mathf.Deg2Rad;
                Vector3 off = Foot(c) - _hold.At;
                return Mathf.Abs(off.x * Mathf.Cos(yaw) - off.z * Mathf.Sin(yaw)) < 1f;
            }


            private float Grows(Pos c)
            {

                if (!_ask.Above && (_hold.Far(Foot(c)) < _hold.Far(_ask.Eye) || Around(c))) return _ask.Side ? -1f : 0f;
                if (_stage != Stage.In || _ask.Side) return 1f;
                Shot3D near = Close();
                return near.Far(Foot(c)) < near.Far(HimFoot) ? _move.Grown(_t, InFor) : 1f;
            }

            private const float BodyWide = 0.22f;


            private float Glass(Pos c)
            {
                float now = _ask.Above && InFront(c) ? 1f : 0f;
                if (_stage != Stage.Turn) return now;
                bool was;
                return Mathf.Lerp(_wasInFront.TryGetValue(c, out was) && was ? 1f : 0f, now, Ease(_t / TurnFor));
            }






            private bool InFront(Pos c)
            {
                bool yes;
                if (!_inFront.TryGetValue(c, out yes)) _inFront[c] = yes = _hold.Far(Foot(c)) < _hold.Far(_ask.Eye) || _ask.Who().Exists(id => Covering(c, BodyFoot(PosOf(id)), id));
                return yes;
            }

            private bool Covering(Pos c, Vector3 foot, int id)
            {
                Vector3 eye = _hold.At - _hold.Forward / _hold.Near;
                var wall = new Bounds(new Vector3(c.X + 0.5f, BoardScene.WallHigh / 2f, -c.Y - 0.5f), new Vector3(1f, BoardScene.WallHigh, 1f));
                float high = HighOf(id);
                for (int side = -2; side <= 2; side++) for (int up = 1; up <= 8; up++)
                {
                    Vector3 to = foot + _hold.Right * (high * BodyWide * side / 2f) + Vector3.up * (high * up / 8f) - eye;
                    float far;
                    if (wall.IntersectRay(new Ray(eye, to), out far) && far < to.magnitude) return true;
                }
                return false;
            }

            private Shot3D Close()
            {
                return StrikeShots.Close(HimFoot, _scene.Scale, _hold.Yaw);
            }

            private Color MarkOf(Pos c, bool person)
            {
                bool him = _ask.Who().Exists(id => c == PosOf(id));
                if (person) return him ? Color.red : Color.blue;
                return Shields(c) ? Color.green : Color.black;
            }


            private bool Shields(Pos c) { return _ask.Rings.Exists(r => r.CoverCut > 0 && InFrontOf(c, r.TargetId)); }


            private bool InFrontOf(Pos c, int id) { return Beside(c, PosOf(id)) && _hold.Far(Foot(c)) < _hold.Far(Foot(PosOf(id))); }


            internal void Include(int id)
            {
                if (!_ask.High || _ask.Who().Contains(id) || _also.Contains(id)) return;
                _also.Add(id);
                _from = _now;
                Aim();
                if (_stage == Stage.Hold) Go(Stage.Turn);
            }


            private Shot3D Hold(float turn)
            {
                if (_ask.Side) return SideHold();
                if (_ask.High)
                {
                    List<Vector3> feet = _ask.Who().Concat(_also).Select(id => Foot(PosOf(id))).ToList();
                    if (_ask.Above) return StrikeShots.Above(_ask.Eye, Foot(PosOf(_ask.Him)), feet, _scene.Scale, _wide);
                    feet.Insert(0, _ask.Eye);
                    return StrikeShots.High(feet, YawOf(_ask), _scene.Scale, _wide);
                }
                Shot3D s = StrikeShots.Shoulder(_ask.Eye, HimFoot, _scene.Scale, turn);
                if (Sweeps) { s.Ppu *= 82f / 96f; s.Shift.x += 22f * _scene.Scale; }

                float low = (_ask.Rings.Count > 0 ? RingMid(s, _ask.Rings[0]) : ChestOf(s, _ask.Him)).y;
                s.Shift.y += Mathf.Clamp(AimLow - low, 0f, 45f) * _scene.Scale;
                Zoomed(ref s);
                return s;
            }


            private void Aim()
            {
                if (Scoped && _move.PushFor == 0f) _zoom = 1f;
                _hold = Hold(0f);
                _aside.Clear();
                if (!_ask.High) foreach (int id in _ask.Who()) Aside(id);
                if (Scoped) _hold = Hold(0f);
                _faint.Clear();
                _wasInFront.Clear();
                foreach (var one in _inFront) _wasInFront[one.Key] = one.Value;
                _inFront.Clear();
                foreach (int id in _ask.Who()) Clear(id);
                if (_ask.Side) Clear(_ask.Me);
            }


            private readonly Dictionary<Pos, Vector3> _aside = new Dictionary<Pos, Vector3>();
            private const float AsideMost = 0.6f;

            private Vector3 Stands(Pos c, bool walks = false) { Vector3 v; return _ask.Side && Fights(_ask, c) ? Foot(c) + Moves(c) : walks ? Foot(c) : BodyFoot(c) + (_aside.TryGetValue(c, out v) ? v : Vector3.zero); }

            private void Aside(int id)
            {
                int at = _ask.Rings.FindIndex(q => q.TargetId == id);
                if (at < 0) return;
                AimRing r = _ask.Rings[at];
                Pos him = PosOf(id);
                float one, wide = (float)_b.SizeOf(_b.Find(id)).Half, left = float.MinValue, right = float.MaxValue;
                float mid = On(_hold, BodyFoot(him), out one).x;
                for (int y = him.Y - 1; y <= him.Y + 1; y++) for (int x = him.X - 1; x <= him.X + 1; x++)
                {
                    var c = new Pos(x, y);
                    if (!TallAt(x, y) && !_b.ClosedDoorAt(c) || Around(c) || _hold.Far(Foot(c)) >= _hold.Far(Foot(him))) continue;
                    float lo = float.MaxValue, hi = float.MinValue, far;
                    for (int i = 0; i < 4; i++)
                    {
                        float px = On(_hold, FootAt(x + i % 2 - 0.5, y + i / 2 - 0.5), out far).x;
                        lo = Mathf.Min(lo, px); hi = Mathf.Max(hi, px);
                    }
                    if ((lo + hi) / 2f < mid) left = Mathf.Max(left, hi); else right = Mathf.Min(right, lo);
                }

                float move = 0f; int sides = 0;
                float fromLeft = left - mid - (float)r.OpenLo * one, fromRight = right - mid - (float)r.OpenHi * one;
                if (left > float.MinValue && (r.OpenLo > -wide + 0.001 || fromLeft > 0f)) { move += fromLeft; sides++; }
                if (right < float.MaxValue && (r.OpenHi < wide - 0.001 || fromRight < 0f)) { move += fromRight; sides++; }
                if (sides > 0) _aside[him] = _hold.Right * Mathf.Clamp(move / sides / one, -AsideMost, AsideMost);
            }

            private void Clear(int id)
            {
                Pos him = id == _ask.Me ? CellAt(_ask.Eye) : PosOf(id);
                int at = _ask.Rings.FindIndex(q => q.TargetId == id);
                float r = at >= 0 ? Mathf.Min(RingMost, RingR(_hold, _ask.Rings[at])) : _ask.Side ? 40f : 30f;
                Vector2 mid = at >= 0 ? RingMid(_hold, _ask.Rings[at]) : ChestOf(_hold, id);
                for (int y = 0; y < _b.Grid.H; y++) for (int x = 0; x < _b.Grid.W; x++)
                {
                    var c = new Pos(x, y);

                    if (c == MyCell || c == him || IsWall(x, y) || Shields(c) || _b.UnitAt(c) == null && _ask.Who().Exists(w => InFrontOf(c, w)) || _ask.Who().Exists(w => c == PosOf(w)) || _hold.Far(Foot(c)) >= _hold.Far(Foot(him))) continue;
                    Vector3 p = _hold.Project(Foot(c));
                    if (p.z < 0.05f) { _faint[c] = 1f; continue; }
                    float one = _hold.Ppu / p.z / _scene.Scale;
                    Vector2 foot = new Vector2(p.x, p.y) / _scene.Scale;
                    if (Mathf.Abs(foot.x - mid.x) < r + one * 0.6f && foot.y < mid.y + r && foot.y + one * Tall > mid.y - r) _faint[c] = 1f;
                }
            }



            private Vector2 On(Shot3D s, Vector3 p, out float one) { Vector3 q = s.Project(p); one = s.Ppu / q.z / _scene.Scale; return new Vector2(q.x, q.y) / _scene.Scale; }


            private static float HighOf(int id) { Unit u = _b.Find(id); return BodyFrac(u, new FigurePosture { Hurt = Bloody(u) }) * Tall * (1.23f / 1.02f); }


            private float NowHigh(int id) { return HighOf(id) * (FigureOf(_b.Find(id)) != null && Crouches(PosOf(id)) ? CrouchKeeps(_b.Find(id)) : 1f); }


            private bool Crouches(Pos c) { return CrouchIn(_ask, c); }
            internal static bool CrouchIn(StrikeAsk ask, Pos c)
            {
                if (ask != null && ask.Side && Fights(ask, c)) return false;
                int at = ask != null ? ask.Rings.FindIndex(r => PosOf(r.TargetId) == c) : -1;
                return at >= 0 ? ask.Rings[at].Crouch : _b.CrouchesAt(c);
            }

            private Vector2 RingMid(Shot3D s, AimRing r)
            {
                float one;
                Vector2 foot = On(s, Stands(PosOf(r.TargetId)), out one);
                return foot + new Vector2((float)r.Side, (float)r.Up) * one;
            }

            private float RingR(Shot3D s, AimRing r) { float one; On(s, Stands(PosOf(r.TargetId)), out one); return (float)r.Radius * one; }

            private Vector2 ChestOf(Shot3D s, int id) { float one; Vector2 foot = On(s, FootOf(id), out one); return foot + new Vector2(0f, NowHigh(id) * 0.6f * one); }

            private Vector2 TopOf(Shot3D s, int id) { float one; Vector2 foot = On(s, FootOf(id), out one); return foot + new Vector2(0f, NowHigh(id) * one); }


            private Vector2 BarOf(Shot3D s, int id)
            {
                Vector2 low = TopOf(s, id) + new Vector2(0f, 5f);
                int at = _ask.Rings.FindIndex(r => r.TargetId == id);
                if (at < 0) return low;
                float tick = RingMid(s, _ask.Rings[at]).y + RingR(s, _ask.Rings[at]);
                if (tick + 6f > low.y && tick - 6f < low.y + HeadRow.BarH * HdK * BarScale / _layer.localScale.x) low.y = tick + 6f;
                return low;
            }

            private float BarScale { get { return _ask.High || Sweeps ? 1.1f : 1.5f; } }


            private Vector2 Live(Vector3 p) { float one; return On(_now, p, out one); }


            private void RingNow(Aimed a, out Vector2 mid, out float r, out float shown)
            {
                int done = Mathf.Clamp(_shots - a.From, 0, a.Rings.Count), i = Mathf.Max(0, done - 1), j = done > 0 ? Mathf.Min(i + 1, a.Rings.Count - 1) : 0;
                float f = Next;
                mid = Vector2.Lerp(RingMid(_now, a.Rings[i]), RingMid(_now, a.Rings[j]), f);
                r = Mathf.Lerp(RingR(_now, a.Rings[i]), RingR(_now, a.Rings[j]), f);
                shown = done < a.Rings.Count ? 1f : 1f - Ease((_lastShot - 0.06f) / 0.22f);
            }




            internal void Take(StrikeAsk ask)
            {
                if (!Alive || Leaving) return;
                _next = null;
                if (ask == null || ask.Me != _ask.Me) { Leave(0f); return; }
                if (ask.Him == _ask.Him) { Switch(_move.Frames(ask), _pick); return; }
                _next = ask;
                Boxes(false);
            }


            internal void SwitchNow() { if (_next != null) Switch(_strikePick.Move.Frames(_next), _strikePick); }


            internal void Switch(StrikeAsk ask, MovePick pick)
            {
                _next = null;
                _pick = pick;
                bool other = ask.Him != _ask.Him || ask.Camera != _ask.Camera || ask.Rooms != _ask.Rooms || ask.High && !new HashSet<int>(ask.Who()).SetEquals(_ask.Who());
                _ask = ask;
                if (_ask.Shoulder) _nearShot = NearOf(_ask.Me, _ask.Hand);
                Aim();
                _sightAge = 1f; _paintAge = 0f; _sightLate = true;
                _sightJobs.Clear();
                if (!other && Zooming) { _told = false; Tags(false); Boxes(false); }
                if (_told && !other) { Boxes(true); Tags(Sweeps); }
                if (!other) return;
                _from = _now;
                _hud = 0f; _ringR = -1f;
                for (int n = 0; n < _fills.Count; n++) Put(n, null, default(Rect));
                Go(Stage.Turn);
            }

            private void Go(Stage s)
            {
                _stage = s; _t = 0f;
                _dim = _group.alpha;
                _nearHad = _near.enabled ? _nearK : 0f;
                StrikePoints();
                if (s == Stage.Turn) _sight = null;
                if (s != Stage.Hold) { _told = false; Tags(false); Boxes(false); return; }
                _now = _hold;
                _sightAge = 0.27f;
                if (!Zooming) Tell();
            }


            private void Tell()
            {
                if (_told) return;
                _told = true;
                Tags(!_playing && Sweeps);
                if (_playing) Boxes(true); else if (_next == null) Refresh(false);
            }


            private void Tags(bool on)
            {
                foreach (TMPro.TextMeshProUGUI t in _tags) UnityEngine.Object.Destroy(t.gameObject);
                _tags.Clear();
                if (!on) return;
                foreach (int id in _ask.Who())
                {
                    if (id == _ask.Him) continue;
                    TMPro.TextMeshProUGUI t = Say(BarOf(_hold, id) + new Vector2(0f, 16f), Loc.T("nightrun.battle.badge_band_shots", _ask.Rings.FindAll(r => r.TargetId == id).Count), Ui.Cyan, 10f);
                    _tags.Add(t);
                }
            }


            internal void Settle() { if (_stage == Stage.Out) return; if (Scoped) { _zoom = 1f; _hold = Hold(0f); } if (_stage != Stage.Hold || !_told) Go(Stage.Hold); }

            internal void Leave(float after)
            {
                if (_stage == Stage.Out || _leaveIn >= 0f) return;
                _leaveIn = after;
                if (after == 0f) Out();
            }

            private void Out()
            {
                _from = _now;
                _next = null;
                foreach (Word w in _words)
                {
                    if (_strikeEnd < 0) _later.Add(w.Board);
                    UnityEngine.Object.Destroy(w.T.gameObject);
                }
                _words.Clear();
                _bullets.Clear();
                _others.Clear();
                Go(Stage.Out);
                if (FastNow) _t = OutFor;
            }


            private void Boxes(bool up)
            {
                if (_boxLayer == null || (_boxLayer.parent == _window) == up) return;
                _boxLayer.SetParent(up ? _window : _view, true);
                if (up) _boxLayer.SetAsLastSibling(); else PlaceLayers();
            }

            internal void Drop()
            {
                if (Alive) _scene.Drop();
                foreach (RawImage f in _fills) if (f != null && f.texture != null) UnityEngine.Object.Destroy(f.texture);
                _strike = null;
                _strikeEnd = -1;
                _talkClock = 0f;
            }

            private void End()
            {
                Boxes(false);
                Drop();
                foreach (Action a in _later) a();
                if (!_playing) Refresh(false);
            }



            internal void Tick(float real)
            {
                if (!Alive) { _strike = null; _strikeEnd = -1; return; }
                if (_hitStop > 0f) { _hitStop -= real; return; }
                if (Screen.width != _sw || Screen.height != _sh) { End(); return; }
                float dt = _playing ? real * Speed : real;
                _t += dt;
                if (_leaveIn > 0f && (_leaveIn -= dt) <= 0f) Out();
                if (_stage == Stage.In && _t >= InFor || _stage == Stage.Turn && _t >= TurnFor) Go(Stage.Hold);
                else if (_stage == Stage.Turn && _t >= TurnFor * _move.TellAt) Tell();
                if (_stage == Stage.Out && _t >= OutFor) { End(); return; }

                if (_fireAt >= 0f) { _fireAt += dt; _lastShot += dt; }
                Pan(dt);
                SideClock(dt);
                if (_push >= 0f) _push += dt;
                _shake = Mathf.Max(0f, _shake - dt * 14f);
                ZoomStep(dt);

                float wall = _ask.Shoulder ? BoardScene.WallFar : BoardScene.WallHigh;
                _scene.WallTop = _stage == Stage.Out ? Mathf.Lerp(wall, BoardScene.WallHigh, Ease(_t / (OutFor * 0.4f))) : wall;
                _now = ShotAt(_t);
                if (_rest > 0 && !Kicking) _rest--;
                else if (_stage == Stage.Hold)
                {

                    if (_playing || _paintAge <= 0f || Kicking) { _scene.Paint(_now); _paintAge = 1f / 24f; }
                    _paintAge -= real;
                }
                else if (_stage == Stage.Turn || _move.Smear == 0f) _scene.Paint(_now);
                else
                {

                    float swept = Mathf.Abs(Mathf.DeltaAngle(_now.Yaw, ShotAt(_t + real * Shutter).Yaw));
                    float open = real * Shutter * (swept > _move.Smear ? _move.Smear / swept : 1f);
                    _scene.Paint(_now, ShotAt(_t + open / 3f), ShotAt(_t + open * 2f / 3f), ShotAt(_t + open));
                }
                _group.alpha = _stage == Stage.In ? _move.InAlpha(_t, InFor) : _stage == Stage.Turn ? _move.TurnAlpha(_dim, _t) : _stage == Stage.Out ? _move.OutAlpha(_dim, _t, OutFor) : 1f;

                _hud = Mathf.MoveTowards(_hud, _told && _fireAt < 0f ? 1f : _fireAt >= 0f || FadesOut ? _hud : 0f, dt / (_told ? 0.3f : 0.1f));
                _ink.Wipe(); _fire.Wipe();
                Reticle(dt);
                Near(dt);
                DrawScope();
                Shots(dt);
                Shocks();
                Words(dt);
                Heads();
            }


            private bool FadesOut { get { return _stage == Stage.Out && _move.Fades; } }


            private void Pan(float dt)
            {
                float to = 0f;
                if (Sweeps && _ask.Shoulder && _shots > 0 && (_shots < _ask.Rings.Count || _lastShot < 0.12f))
                {
                    AimRing r = _ask.Rings[Mathf.Min(Next > 0f ? _shots : _shots - 1, _ask.Rings.Count - 1)];
                    to = 0.15f * Mathf.DeltaAngle(StrikeShots.Facing(_ask.Eye, HimFoot), StrikeShots.Facing(_ask.Eye, FootAt(r.X, r.Y)));
                }
                if (dt > 0f) _pan = Mathf.SmoothDamp(_pan, to, ref _panSpeed, 0.4f, Mathf.Infinity, dt);
            }


            private Shot3D ShortWay(Shot3D to) { to.Yaw = _from.Yaw + Mathf.DeltaAngle(_from.Yaw, to.Yaw); return to; }

            private Shot3D ShotAt(float t)
            {
                switch (_stage)
                {
                    case Stage.In: return _move.In(_ask, _from, Close(), _hold, t, InFor);
                    case Stage.Turn: return _move.Turn(_from, ShortWay(_hold), t, TurnFor);
                    case Stage.Out: return t >= OutFor ? _scene.Board : _move.Out(_from, ShortWay(_scene.Board), t, OutFor);
                }
                Shot3D h = Mathf.Abs(_pan) > 0.01f ? Hold(_pan) : _hold;
                if (_fireAt >= 0f && !_ask.Side)
                {
                    int n = Mathf.Max(1, _ask.Rings.Count);
                    h.Ppu *= 1f + 0.05f * Ease(_fireAt / (n * Gap)) - 0.01f * Ease((_fireAt - 0.6f) / 0.6f);
                }
                if (_ask.Side) h.Ppu *= Punch;
                Kick(ref h);
                if (_push >= 0f) h.Ppu *= 1f + 0.14f * Ease(_push / PushIn);
                if (_shake > 0f && ModSettings.ScreenShake) h.Shift += new Vector2(Mathf.Sin(_t * 91f), Mathf.Cos(_t * 73f) * 0.8f) * (_shake * _scene.Scale);
                return h;
            }



            private void Reticle(float dt)
            {
                _sightAge += dt;
                if (_stage != Stage.Hold || _fireAt >= 0f) _sightJobs.Clear();
                else if (_sightLate) _sightLate = false;
                else if (_sightAge >= 0.3f && _ask.Hands.Count > 0)
                {
                    _sightAge = 0f;
                    _sightJobs.Clear();
                    _sightJobs.Enqueue(Look);
                    for (int n = 0; n < _ask.Hands.Count; n++) { int hand = n; _sightJobs.Enqueue(() => Outline(hand)); }
                }
                if (_sightJobs.Count > 0) _sightJobs.Dequeue()();
                while (_fills.Count < _ask.Hands.Count) { RawImage f = Centered("fill").gameObject.AddComponent<RawImage>(); f.transform.SetParent(_fillLayer, false); f.raycastTarget = f.enabled = false; _fills.Add(f); }
                for (int n = 0; n < _fills.Count; n++)
                {
                    RawImage fill = _fills[n];
                    if (n >= _ask.Hands.Count) { fill.enabled = false; continue; }
                    Aimed a = _ask.Hands[n];
                    Vector2 mid; float r, left;
                    RingNow(a, out mid, out r, out left);
                    if (_fireAt < 0f && n == 0)
                    {
                        _ringR = _ringR < 0f ? r : Mathf.Lerp(_ringR, r, 1f - Mathf.Exp(-dt * 14f));
                        r = _ringR;
                    }
                    float shown = _hud * left;
                    fill.color = new Color(1f, 1f, 1f, shown * (_fireAt >= 0f ? 1f - Ease(_fireAt / 0.1f) : 1f));
                    fill.enabled = fill.color.a > 0f && fill.texture != null && !Kicking;
                    if (shown > 0f && a.Rings[0].Radius > 0.0) Circle(mid, r * Mathf.Lerp(1.7f, 1f, Ease(_hud)), shown, Thin(a.Rings[0].TargetId));
                }
            }


            private readonly Queue<Action> _sightJobs = new Queue<Action>();

            private void Outline(int n)
            {
                Aimed a = _ask.Hands[n];
                Vector2 mid; float r, left;
                RingNow(a, out mid, out r, out left);
                r = Mathf.Min(RingMost, r);
                AimRing ring = a.Rings[0];
                float one;
                Vector2 foot = On(_now, Stands(PosOf(ring.TargetId)), out one);
                bool any, behind, covered = ring.CoverCut > 0; Rect box;
                Texture2D t = _sight.Fill(mid, r, ring, foot, one, covered, null, out any, out behind, out box);
                if (any || !covered && !behind) { Put(n, t, box); return; }
                UnityEngine.Object.Destroy(t);
                _sightJobs.Enqueue(() => Put(n, _sight.Fill(mid, r, ring, foot, one, covered, new StrikeSight(_scene.Scene, _seen, true), out any, out behind, out box), box));
            }

            private void Put(int n, Texture2D t, Rect box)
            {
                RawImage fill = _fills[n];
                if (fill.texture != null) UnityEngine.Object.Destroy(fill.texture);
                fill.texture = t;
                fill.rectTransform.sizeDelta = box.size;
                fill.rectTransform.anchoredPosition = box.center;
            }

            private static readonly Vector2[] Four = { Vector2.right, Vector2.left, Vector2.up, Vector2.down };


            private float Thin(int id)
            {
                if (!_ask.Shoulder) return 1f;
                float one;
                On(_now, Stands(PosOf(id)), out one);
                return Mathf.Min(1f, one / 96f);
            }

            private void Circle(Vector2 mid, float r, float shown, float thick)
            {
                Color dark = Ink, light = White;
                dark.a = 0.85f * shown; light.a = shown;
                _ink.Ring(mid, r - 2f * thick, r + 2f * thick, dark);
                foreach (Vector2 d in Four) _ink.Line(mid + d * (r - 5f * thick), mid + d * (r + 5f * thick), 4f * thick, 4f * thick, dark);
                _ink.Ring(mid, r - thick, r + thick, light);
                foreach (Vector2 d in Four) _ink.Line(mid + d * (r - 4f * thick), mid + d * (r + 4f * thick), 2f * thick, 2f * thick, light);
            }

            private Rect _seen;


            private void Look()
            {
                Vector2 lo = ChestOf(_now, _ask.Him), hi = lo;
                foreach (AimRing one in _ask.Rings)
                {
                    Vector2 m = RingMid(_now, one); float r = RingR(_now, one);
                    lo = Vector2.Min(lo, m - new Vector2(r, r)); hi = Vector2.Max(hi, m + new Vector2(r, r));
                }
                _seen = Rect.MinMaxRect(lo.x - 40f, lo.y - 40f, hi.x + 40f, hi.y + 40f);
                _sight = new StrikeSight(_scene.Scene, _seen);
            }


            private float OutBeside(float w, float maxX)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                foreach (int id in _ask.Who())
                {
                    lo = Mathf.Min(lo, _boxLayer.InverseTransformPoint(_layer.TransformPoint(new Vector3(Flank(id, -1f), 0f))).x);
                    hi = Mathf.Max(hi, _boxLayer.InverseTransformPoint(_layer.TransformPoint(new Vector3(Flank(id, 1f), 0f))).x);
                }
                bool left = lo - VLeft > VLeft + AreaW - hi;
                return Mathf.Clamp(left ? lo - w : hi, VLeft + 2f, maxX);
            }


            private float Flank(int id, float side) { float one; Vector2 foot = On(_hold, Stands(PosOf(id)), out one); return foot.x + side * Mathf.Max(0.37f * HighOf(id), (float)_b.SizeOf(_b.Find(id)).Half) * one; }


            private bool OnMe(float x, float y, float w, float h)
            {
                float one; Vector2 foot = On(_hold, _ask.Eye, out one);
                Vector3 a = _boxLayer.InverseTransformPoint(_layer.TransformPoint(new Vector3(foot.x - one * 0.5f, foot.y + one * Tall))), b = _boxLayer.InverseTransformPoint(_layer.TransformPoint(new Vector3(foot.x + one * 0.5f, foot.y)));
                return x < b.x && x + w > a.x && y < -b.y && y + h > -a.y;
            }


            private static bool UnderLife(float right, float y)
            {
                Vector3 low = _boxLayer.InverseTransformPoint(_lifeBack.TransformPoint(new Vector3(_lifeLeft, -(TopY + TopH))));
                return right > low.x && y < -low.y;
            }

            internal bool PlaceBadge(Pos cell, float w, float h, ref float x, ref float y)
            {
                if (!_told) return false;
                int id = _ask.Who().Find(q => PosOf(q) == cell);
                Aimed a = _ask.Hands.Find(q => q.Target == id);
                Vector2 top = BarOf(_hold, id) + new Vector2(0f, 17f);
                float mid = top.x, r = 30f, level = top.y - r;
                if (a != null) { Vector2 m = RingMid(_hold, a.Rings[0]); mid = m.x; r = Mathf.Min(RingMost, RingR(_hold, a.Rings[0])); top.y = Mathf.Max(top.y, m.y + r + 9f); level = m.y; }
                Vector3 at = _boxLayer.InverseTransformPoint(_layer.TransformPoint(new Vector3(mid, top.y)));
                float maxX = Mathf.Max(VLeft + 2f, VLeft + AreaW - w - 2f), over = -at.y - h;
                if (over >= VTop + 2f && !(_ask.Above && (OnMe(at.x - w / 2f, over, w, h) || UnderLife(at.x + w / 2f, over)))) { x = Mathf.Clamp(at.x - w / 2f, VLeft + 2f, maxX); y = UnderTask(x, over); return true; }
                if (Sweeps) { x = OutBeside(w, maxX); y = Mathf.Clamp(-at.y, VTop + 2f, VBar - h - 4f); return true; }

                Aimed next = _ask.Hands.Find(q => q.Target != id);
                bool left = _ask.High && next != null && mid < RingMid(_hold, next.Rings[0]).x;
                Func<bool, Vector3> by = l => _boxLayer.InverseTransformPoint(_layer.TransformPoint(new Vector3(l ? Mathf.Min(mid - r, Flank(id, -1f)) - 24f : Mathf.Max(mid + r, Flank(id, 1f)) + 24f, level)));
                Vector3 side = by(left);
                if (!left && (!_ask.High || _ask.Above) && side.x > maxX) { left = true; side = by(true); }
                x = Mathf.Clamp(left ? side.x - w : side.x, VLeft + 2f, maxX); y = Mathf.Clamp(-side.y - h / 2f, VTop + 2f, VBar - h - 4f);
                return true;
            }



            private Vector2 Barrel { get { return new Vector2(Mathf.Cos(BarrelUp * Mathf.Deg2Rad), Mathf.Sin(BarrelUp * Mathf.Deg2Rad)); } }

            private void Near(float dt)
            {
                float k = _stage == Stage.In ? _move.NearIn(_t, InFor) : _stage == Stage.Turn ? _move.NearTurn(_nearHad, _t, TurnFor) : _stage == Stage.Out ? _move.NearOut(_nearHad, _t, OutFor) : 1f;
                _near.enabled = _ask.Shoulder && k > 0f;
                _nearK = k;
                if (!_near.enabled)
                {
                    _gunSheet.enabled = _handSheet.enabled = false;

                    float size; Vector2 me = On(_now, _ask.Eye, out size);
                    int next = _ask.Rings.Count > 0 ? _ask.Rings[Mathf.Clamp(_shots, 0, _ask.Rings.Count - 1)].TargetId : _ask.Him;
                    _muzzle = me + new Vector2(0.55f * Mathf.Sin((StrikeShots.Facing(_ask.Eye, Foot(PosOf(next))) - _now.Yaw) * Mathf.Deg2Rad), 1.12f) * size;
                    return;
                }

                Vector2 aimed = _ask.Rings.Count > 0 ? RingMid(_hold, _ask.Rings[0]) : ChestOf(_hold, _ask.Him);
                float gap = Mathf.Clamp(_ask.Rings.Count > 0 ? RingR(_hold, _ask.Rings[0]) + 16f : 44f, Sweeps ? 104f : _ask.Rings.Count > 1 ? 74f : 44f, Sweeps ? 104f : GapMost), big = _nearShot.Big;
                Vector2 tip = new Vector2(_nearShot.Muzzle.x - _nearShot.Pivot.x, _nearShot.Pivot.y - _nearShot.Muzzle.y), at = aimed - Barrel * gap - tip * big;
                if (k < 1f)
                {
                    float one; Vector2 foot = On(_now, _ask.Eye, out one);
                    k = Ease(k);
                    big = Mathf.Lerp(Mathf.Clamp(one * 0.93f / 105f, 0.2f, 3f) * _nearShot.Big / 2f, _nearShot.Big, k);
                    at = Vector2.Lerp(foot + new Vector2(0f, one * 0.75f), at, k);
                }

                float want = 0f, limit = _nearShot.Under != null ? TurnMost : ArmTurn * GunShare;
                Bullet on = _bullets.FindLast(b => b.Age >= 0f);
                if (on != null)
                {
                    Vector2 to = Live(on.Pen.By), v;
                    if (_shots < _ask.Rings.Count) to = Vector2.Lerp(to, RingMid(_now, _ask.Rings[_shots]), Next);
                    v = to - at;
                    Vector2 arm = tip * big - Joint(big);
                    v -= Joint(big);
                    float cross = Barrel.x * arm.y - Barrel.y * arm.x;
                    want = Mathf.DeltaAngle(BarrelUp, (Mathf.Atan2(v.y, v.x) - Mathf.Asin(Mathf.Clamp(cross / v.magnitude, -1f, 1f))) * Mathf.Rad2Deg);
                    want = Mathf.Clamp(want, -limit, limit);
                    if (_back >= 0f) { _back += dt; want *= 1f - Ease(_back / 0.35f); }
                    if (on.Age > Gap && _back < 0f) _back = 0f;
                }
                _turned = _back >= 0f || _snap ? want : Mathf.Lerp(_turned, want, 1f - Mathf.Exp(-dt / 0.02f));
                _snap = false;
                _recoil.Tick(dt);
                Pose(at, big);
                _muzzle = Mouth();
            }

            private float _nearK, _nearHad;
            private Vector2 _muzzle;
            private bool _snap;

            private readonly NearRecoil _recoil = new NearRecoil();
            private static readonly Vector2 Shoulder = new Vector2(66f, 64f);
            private Vector2 _at; private float _big;


            private Vector2 Joint(float big) { return _nearShot.Under == null ? Vector2.zero : new Vector2(Shoulder.x - _nearShot.Pivot.x, _nearShot.Pivot.y - Shoulder.y) * big; }


            private void Pose(Vector2 at, float big)
            {
                float open = Opened;
                _at = at + SlideOff * open; _big = big;
                Color c = BodyTint(_ask.Me);
                if (_flash < ShotLightTime && _litLayer != null) c = Color.Lerp(ByShot(c), c, _flash / ShotLightTime);
                c.a *= 1f - open;
                _gunSheet.color = _near.color = _handSheet.color = c;
                bool parts = _nearShot.Under != null;
                _gunSheet.Show(_nearShot.Under, _nearShot.Uv, _nearShot.Size, 1, WithGun);
                _near.Show(_nearShot.Tex, _nearShot.Uv, _nearShot.Size, parts ? 32 : 1, parts ? (Func<Vector2, Vector2>)WithBody : WithGun);
                _handSheet.Show(_nearShot.Over, _nearShot.Uv, _nearShot.Size, 1, WithGun);
            }

            private Vector2 Turned(Vector2 pic, float angle)
            {
                Vector2 j = Joint(_big), q = new Vector2(pic.x - _nearShot.Pivot.x, _nearShot.Pivot.y - pic.y) * _big;
                return _at + j + (Vector2)(Quaternion.Euler(0f, 0f, angle) * (q - j));
            }


            private float GunShare { get { return _nearShot.Under != null ? 1f : 0.55f; } }

            private Vector2 WithGun(Vector2 pic)
            {
                return Turned(pic, _turned + _recoil.Rise * GunShare) - Barrel * (_recoil.Back * GunShare);
            }

            private Vector2 WithBody(Vector2 pic)
            {
                float arm = Ease((pic.x - Shoulder.x) / 24f), head = Ease((58f - pic.y) / 10f) * Ease((pic.x - 42f) / 6f);
                float arms = Mathf.Clamp(_turned, -ArmTurn, ArmTurn);
                Vector2 body = Turned(pic, arms * 0.2f + _turned - arms + _recoil.Lean) - Barrel * Mathf.Lerp(_recoil.Push, _recoil.Nod, head);
                return Vector2.Lerp(body, WithGun(pic), arm * (1f - head));
            }



            private static string Key(BattleEvent e) { return e.UnitId + "," + e.TargetId + "," + e.Amount + "," + e.EndX + "," + e.EndY + "," + e.Roll; }




            internal void Shoot(ShotPath p, BattleEvent? shot)
            {
                bool mine = shot == null || shot.Value.UnitId == _ask.Me;
                if (mine && _fireAt < 0f) { _fireAt = 0f; Tags(false); }
                ShotSpot stop = p.To;
                Vector3 by;
                Color[] tints = ShotArt.Dust;
                float passes = 1f;
                if (shot == null) by = FootAt(p.To.X, p.To.Y) + Vector3.up * (p.Pellet ? Mathf.Max(0f, p.To.High) : Tall * 0.6f);
                else
                {
                    BattleEvent e = shot.Value;
                    var how = (ShotOutcome)e.Outcome;
                    if (how == ShotOutcome.Hit || how == ShotOutcome.Blocked || p.Stray) tints = ShotArt.Blood;
                    else if (how == ShotOutcome.Cover || how == ShotOutcome.BlockedCover) tints = ShotArt.Fire;

                    float gun = (float)_b.Cfg.MuzzleHeight, end = stop.High, down = end < 0f ? gun / (gun - end) : 1f;
                    stop = new ShotSpot(p.From.X + (stop.X - p.From.X) * down, p.From.Y + (stop.Y - p.From.Y) * down, Mathf.Clamp(end, 0f, WallMost));
                    Vector2 a, b;
                    ShotSpan(e, out a, out b);
                    Pos him = PosOf(e.TargetId);
                    Vector2 way = b - a, mid = a + way * Mathf.Clamp01(Vector2.Dot(new Vector2(him.X, him.Y) - a, way) / way.sqrMagnitude);
                    if (!p.Miss) mid = b;
                    float high = Mathf.Lerp(gun, end, (mid - a).magnitude / way.magnitude);
                    if (p.Miss && how == ShotOutcome.Pass)
                    {

                        BodySize body = _b.SizeOf(_b.Find(e.TargetId));
                        double cx, cy; _b.BodyCenter(him, out cx, out cy);
                        Vector2 off = mid - new Vector2((float)cx, (float)cy);
                        float inside = (float)body.Edge(_b.Cfg) - off.magnitude;
                        if (inside > 0f && high < body.Tall(Crouches(him)))
                        {
                            Vector2 push = off.normalized * inside;
                            mid += push; stop.X += push.x; stop.Y += push.y;
                        }
                    }
                    by = FootAt(mid.x, mid.y) + Vector3.up * high;
                    if (how == ShotOutcome.Blocked || how == ShotOutcome.Cover || how == ShotOutcome.BlockedCover) by = StrikePen.World(stop);
                    else by = FootOf(e.TargetId) + by - BodyFoot(him);
                    if (by.y < 0f) by = StrikePen.World(stop);
                    else if (how == ShotOutcome.Pass || how == ShotOutcome.Dodge) passes = Mathf.Min(0.97f, p.Passes / p.Fly);
                    _spots[Key(e)] = by;
                    if (how == ShotOutcome.Dodge && (mine || !_ask.Shoulder || e.TargetId != _ask.Me)) DodgeAt(e.TargetId, p.Passes);
                }
                if (!mine)
                {

                    int by1 = shot.Value.UnitId;
                    if (_now.Project(FootOf(by1)).z >= 0.1f) _others.Add(new Bullet { Path = p, Tints = tints, Pen = new StrikePen(p, FootOf(by1) + Vector3.up * (Tall * 0.6f), by, passes, stop, tints == ShotArt.Dust, _cell) });
                    return;
                }
                _shots++;
                _lastShot = 0f;
                var one = new Bullet { Path = p, Tints = tints, Heavy = Scoped };
                Func<StrikePen> pen = () => new StrikePen(p, _now.Back(_muzzle * _scene.Scale, _now.Project(_ask.Eye).z), by, passes, stop, tints == ShotArt.Dust, _cell);
                one.Pen = pen();
                _bullets.Add(one);
                _back = -1f;
                if (_ask.Shoulder)
                {

                    _snap = true;
                    Near(0f);
                    one.Pen = pen();
                }
                _shake = 1.6f;
                if (!_ask.Shoulder) return;
                WeaponSpec held = _b.MyHand(_ask.Hands.Count > 1 && _shots > _ask.Hands[1].From ? 1 - _ask.Hand : _ask.Hand).Weapon;
                _recoil.Fire(held.Zap != ZapKind.None ? 0 : held.RecoilWater);
                _muzzle = Mouth();
                _fire.Wipe();
                Flame();
            }


            internal void Flash(float big) { _flash = 0f; _flashBig = big; }


            internal void Push() { _push = 0f; }

            internal void Shake(float amp) { _shake = Mathf.Max(_shake, amp * 40f); }


            internal void DodgeAt(int id, float land) { After(Mathf.Max(0f, land - 0.08f), () => Dodge(id)); }


            private void Dodge(int id)
            {
                _dodger = id;
                Vector3 r = !_ask.Side ? _hold.Right : id == _ask.Me ? -Along : Along;
                Pos at = PosOf(id), side = new Pos(at.X + Mathf.RoundToInt(r.x), at.Y - Mathf.RoundToInt(r.z));
                bool wall = !_b.Grid.InBounds(side) || IsWall(side.X, side.Y);
                if (wall && _ask.Side) { r = _hold.Forward; r.y = 0f; r.Normalize(); }
                DodgeGhost(id, Vector2.zero, new Vector2(r.x, r.z) * (wall ? -1f : 1f));
            }


            private void Flying(Scene3D scene)
            {
                foreach (Bullet b in _bullets) Flying(scene, b);
                foreach (Bullet b in _others) Flying(scene, b);
            }

            private void Flying(Scene3D scene, Bullet b)
            {
                float fly = b.Cut ? 0f : b.Path.Fly;
                b.Pen.Use(scene, _now);
                if (!b.Cut) ShotArt.Bullet(b.Pen, b.Path, b.Age, b.Heavy);
                b.Pen.Use(scene, _now);
                if (b.Age >= fly) ShotArt.Splash(b.Pen, b.Tints, b.Pen.Stop(b.Path.From, b.Path.To), b.Path.From, b.Age - fly);
            }

            private void Shots(float dt)
            {
                foreach (Bullet b in _others) b.Age += dt;
                foreach (Bullet b in _bullets)
                {
                    b.Age += dt;
                    if (b.Heavy && !b.Path.Miss && b.Age >= b.Path.Fly && b.Age - dt < b.Path.Fly) { _hitStop = HitStop; _scene.Paint(_now); }
                    if (b.Age < b.Path.Fly || b.Tints != ShotArt.Fire) continue;
                    Vector2 hole = Live(b.Pen.End);
                    _ink.Box(hole, 5f, 5f, new Color32(214, 160, 96, 255));
                    _ink.Box(hole, 3f, 3f, Ink);
                }
                Flame();
                _flash += dt;
            }

            private void Flame()
            {
                if (_bullets.Count == 0 || Scoped) return;
                Vector2 way = Live(_bullets[_bullets.Count - 1].Pen.By) - _muzzle;
                float size = NearCell;
                if (!_near.enabled) { On(_now, _ask.Eye, out size); size *= 0.5f; }
                _muzzleFire.Mid = _muzzle; _muzzleFire.Cell = size;
                _muzzleFire.Turn = _near.enabled ? BarrelUp + _turned + _recoil.Rise * GunShare : Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
                ShotArt.Flash(_muzzleFire, MuzzlePen.Muzzle, MuzzlePen.Ahead, _flashBig, true, _flash);
            }




            internal void Say(Pos tile, string text, Color color, float big, BattleEvent? shot, Action onBoard)
            {
                Unit u = _b.UnitAt(tile);
                Vector2 at;
                float size = 16f * big;
                Vector3 hung;
                if (shot != null && _spots.TryGetValue(Key(shot.Value), out hung)) 
                {
                    at = Live(hung) + new Vector2(0f, 7f); size = 9f;

                    at.x += 18f * Mathf.Sign(ChestOf(_now, shot.Value.TargetId).x - at.x);
                    at.y = Mathf.Max(at.y, -90f);
                }
                else if (_ask.Side && u != null && (u.Id == _ask.Me || u.Id == _ask.Him)) at = OverHead(u.Id);
                else if (u != null && u.Id == _ask.Me) { at = new Vector2(-_wide / 2f + 60f, 24f); size = 12f; }
                else
                {
                    int id = u != null ? u.Id : -1, n;
                    float one;
                    Vector2 foot = On(_now, Foot(tile), out one);
                    if (_now.Project(Foot(tile)).z < 0.1f || Mathf.Abs(foot.x) > _wide / 2f - 20f || Mathf.Abs(foot.y) > 135f) { _later.Add(onBoard); return; }
                    _rows.TryGetValue(id, out n);
                    _rows[id] = n + 1;
                    Vector2 chest = u != null ? ChestOf(_now, id) : foot;
                    float beside = 0.42f * one + 16f;
                    at = chest + new Vector2(chest.x + beside > _wide / 2f - 30f ? -beside : beside, 21f + 19f * n);
                }
                at.y = Mathf.Min(at.y, 118f);
                TMPro.TextMeshProUGUI t = Say(at, text, color, size);
                Vector2 put = t.rectTransform.anchoredPosition;
                float step = at.y > 90f ? -6f : 6f;
                while (_words.Exists(w => Mathf.Abs(w.At.x - put.x) < 34f && Mathf.Abs(w.At.y - put.y) < 0.6f * (size + w.T.fontSize))) put.y += step;
                t.rectTransform.anchoredPosition = put;
                _words.Add(new Word { T = t, At = put, Board = onBoard });
            }


            internal void Rehearse()
            {
                Say(Vector2.zero, "-0123456789", Color.red, 10f); Say(Vector2.zero, Loc.T("nightrun.battle.float_miss"), Ui.Dim, 10f);
                Shoot(new ShotPath(ShotSpot.Chest(MyCell), ShotSpot.Chest(PosOf(_ask.Him))), null);
                Flash(1f);
                Shots(0f);
            }


            private TMPro.TextMeshProUGUI Say(Vector2 at, string text, Color color, float size)
            {
                TMPro.TextMeshProUGUI t = Ui.Text(_layer, at.x + _wide / 2f - 60f, 135f - at.y - 10f, 120f, 20f, size, TMPro.TextAlignmentOptions.Center, color, text);
                t.enableWordWrapping = false;
                ShotArt.FloatEdge(t);
                float side = _wide / 2f - t.preferredWidth / 2f - 6f;
                t.rectTransform.anchoredPosition += new Vector2(Mathf.Clamp(at.x, -side, side) - at.x, 0f);
                return t;
            }

            private void Words(float dt)
            {
                for (int i = _words.Count - 1; i >= 0; i--)
                {
                    Word w = _words[i];
                    w.Age += dt;
                    if (w.Age >= 0.8f) { UnityEngine.Object.Destroy(w.T.gameObject); _words.RemoveAt(i); continue; }
                    w.T.rectTransform.anchoredPosition = w.At + new Vector2(0f, 7f * Ease(w.Age / 0.3f));
                    w.T.alpha = Mathf.Clamp01((0.8f - w.Age) / 0.2f);
                }
            }


            private void Heads()
            {
                foreach (KeyValuePair<RectTransform, string> h in _heads.Values) h.Key.gameObject.SetActive(false);
                if (!_told && !FadesOut || _ask.Rooms != null) return;
                foreach (int id in _ask.Who())
                {
                    Unit u = _b.Find(id);
                    if (u.Down || _toppling.Contains(id)) continue;
                    KeyValuePair<RectTransform, string> was;
                    if (!_heads.TryGetValue(id, out was)) was = new KeyValuePair<RectTransform, string>(Ui.Rect(_pane, "head", 0f, 0f, CanvasW, CanvasH), "");
                    RectTransform head = was.Key;
                    head.gameObject.SetActive(true);
                    string sig = ShownHp(u) + "," + ShownTemp(u);
                    float w = HeadRow.Wide * HdK, h = HeadRow.BarH * HdK;
                    if (sig != was.Value)
                    {
                        BattleView.Clear(head);
                        DrawHpBar(head, u, new HeadRow.Box(0f, 0f, w, h));
                    }
                    _heads[id] = new KeyValuePair<RectTransform, string>(head, sig);
                    Vector2 top = BarOf(_now, id);
                    float k = _layer.localScale.x, z = BarScale;
                    head.localScale = new Vector3(z, z, 1f);
                    head.anchoredPosition = new Vector2((top.x + _wide / 2f) * k - w * z / 2f, -(135f - top.y) * k + h * z);
                }
            }
        }
    }
}
