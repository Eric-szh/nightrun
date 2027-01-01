using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal static partial class BattleView
    {

        private const float SideIn = 0.5f, SideRunIn = 0.55f;
        private const float SideAfter = 0.6f;
        private const float RunSwing = 0.12f;
        private const float WoundOut = 0.12f;
        private const float StabContact = 0.16f;

        private static int _runAt = -1;
        private static StrikeAsk _runAsk;
        private static int _runFor = -1;
        private static float _runSince;
        private static MovePick _runPick;


        private static void RunPicked()
        {
            int was = _runFor;
            Func<Pos, BattleAction> to;
            Unit him = _playing ? null : LandingTarget(out to);
            _runFor = him != null ? him.Id : -1;
            if (him != null) _runPick = PickMove(RunAsk(him.Id, _b.Player.Pos));
            if (him != null && _runFor != was) _runSince = Time.unscaledTime;
        }


        private static void StrikeOnPlay(StrikeAsk ask)
        {
            _runFor = ask.Him;
            _runSince = 0f;
            _runPick = PickMove(ask);
        }

        private static StrikeAsk RunAsk(int him, Pos lands) { return new StrikeAsk { Camera = StrikeCamera.Side, Me = _b.Player.Id, Him = him, Hand = -1, Eye = Foot(lands), Runs = true }; }


        private static float ContactOf(BattleEvent e, int hand)
        {
            FigureActor a = Shocking(e.UnitId) ? null : ActorOf(e.UnitId);
            if (a == null) return StabContact;
            hand = a.Look.Striker(hand);
            bool quick;
            a.Look.Strike(Misses(e), hand, e.Light, false, out quick);
            return quick ? LightContact : a.Look.Slams(hand) ? SlamContact : StabContact;
        }


        private static bool Misses(BattleEvent e) { return FigureActs.Of(e) == FigureAct.StrikeMiss && (_strike == null || e.Outcome != (int)ShotOutcome.Dodge); }


        private static void Strikes(BattleEvent e, int hand, float stays)
        {
            if (_strike == null) return;
            float at = ContactOf(e, hand);
            _strike.Swing(!Misses(e) && at < SlamContact, at, stays);
        }


        private static void RunBegin()
        {
            int hit, run = _lastDid == ActionType.Charge || _lastDid == ActionType.Cqb || _lastDid == ActionType.Melee ? _order.ChargeAt(out hit) : hit = -1;
            if (hit < 0 || !ModSettings.ShoulderCam || FastNow) return;

            if (_queue[hit].TargetId != _runFor || Time.unscaledTime - _runSince < DoubleWithin) return;
            _runAsk = RunAsk(_queue[hit].TargetId, _queue[hit].From);
            _runAsk.Runs = run >= 0;
            _runAt = run;
            _strikeEnd = _order.StrikeEnd(hit);
            if (run < 0 || RunTime <= RunTurn) StrikeOpen(_runAsk, _runPick);
        }


        private static float RunTime { get { return Pace.Walk(_b.Find(_runAsk.Me), Math.Max(1, _queue[_runAt].Amount)); } }
        private static float RunTurn { get { return _runPick.Move.InFor(_runAsk, StrikeView.YawOf(_runAsk)); } }


        private static float RunBeat(int index, float walk)
        {
            if (index != _runAt) return walk;
            float wait = RunTime - RunTurn;
            if (_strike == null) After(wait, () => StrikeOpen(_runAsk, _runPick));
            return ActorOf(_runAsk.Me) != null ? RunTime - RunSwing : RunTime;
        }


        private static bool RunHolds() { return _wait <= 0f && _queueAt == _runAt && _strike.Left > RunTime; }


        private static void MissedCut(BattleEvent e, int hand)
        {
            bool dodge = e.Outcome == (int)ShotOutcome.Dodge;
            if (_strike == null)
            {
                if (dodge) FxDodge(e.TargetId, FxBody(PosOf(e.UnitId)));
                FxSay(HitWord.Miss(e));
                return;
            }
            float at = ContactOf(e, hand);
            if (dodge) _strike.DodgeAt(e.TargetId, at);
            After(at, () => FxSay(HitWord.Miss(e, true)));
        }



        private const float TalkWait = 0.06f;
        private static StrikeAsk _talk;


        private static void TalkFrame(TalkDef d)
        {
            if (d.With == null || !DialogBox.IsOpen || !ModSettings.ShoulderCam) { TalkOver(); return; }
            Rect[] rooms = DialogBox.Free;
            if (_talk != null && _talk.Him == d.With && rooms.Zip(_talk.Rooms, (now, was) => was.yMax <= now.yMax && was.xMin >= now.xMin).All(fits => fits)) return;
            _talk = Framed(StrikeCamera.Side, -1, _b.Find(d.With.Value));
            _talk.Rooms = rooms;
            Refresh(false);
        }


        private static void TalkOver()
        {
            if (_talk == null) return;
            _talk = _strikeAsk = null;
            if (_strike != null) _strike.Leave(0f);
        }




        private static StrikeAsk AskStrike()
        {
            if (_talk != null) return _talk;
            if (!ModSettings.ShoulderCam || _playing || _b.IsOver || FanOn()) return null;
            if (_actPick != null) return AskAct();
            if (_trapMode != 0) return AskPick();
            Unit t = PendingTarget();
            if (t == null) return null;
            AttackPlan plan = PlanAttack(t);

            if (!plan.Ok && !(plan.Way == AttackWay.Zap && _strike != null && _strike.Shouldering)) return null;
            int hand = plan.Action.Hand;
            switch (plan.Way)
            {
                case AttackWay.Melee: return Framed(StrikeCamera.Side, hand, t);
                case AttackWay.Zap: return Framed(StrikeCamera.Shoulder, hand, t);
                case AttackWay.Shoot:
                    WeaponSpec gun = _b.MyHand(hand).Weapon;
                    return Framed(StrikeCameras.Of(gun, _b.ModeOf(gun)), hand, t, _b.AimRings(_b.PreviewShot(hand, t)));
            }
            return null;
        }


        private static StrikeCamera PickCamera(int mode)
        {
            switch (mode)
            {
                case SkillPickLight: case SkillPickKnock: case SkillPickPower: return StrikeCamera.Side;
                case SkillPickVolley: return StrikeCamera.High;
            }
            return StrikeCamera.None;
        }

        private static StrikeAsk AskPick()
        {
            StrikeCamera camera = PickCamera(_trapMode);
            Unit t = _trapPick.HasValue ? _b.UnitAt(_trapPick.Value) : null;
            string why;
            if (camera == StrikeCamera.None || t == null || !CanDo(PickAction(_trapMode, t), out why)) return null;
            if (_trapMode != SkillPickVolley) return Framed(camera, _hand, t);

            Unit first = _b.Find(_dualFirst);
            StrikeAsk ask = Framed(first == t ? StrikeCamera.Shoulder : camera, _hand, first,
                _b.AimRings(_b.PreviewVolley(_hand, first, null)), _b.AimRings(_b.PreviewVolley(1 - _hand, t, first == t ? null : first)));
            ask.ByHand.Add(new KeyValuePair<int, int>(_hand, first.Id));
            ask.ByHand.Add(new KeyValuePair<int, int>(1 - _hand, t.Id));
            return ask;
        }


        private static StrikeAsk AskAct()
        {
            if (!_actAt.HasValue) return null;
            int gun = GunHand();
            StrikeCamera camera = StrikeCameras.Of(_actPick, gun >= 0);
            if (camera == StrikeCamera.None) return null;
            var who = new List<int> { _actAt.Value.TargetId };
            if (camera == StrikeCamera.High) foreach (HitForecast h in _actFore.Hits) if (!who.Contains(h.OnId) && h.OnId != _b.Player.Id) who.Add(h.OnId);
            var rings = new List<AimRing>[who.Count];
            for (int i = 0; i < rings.Length; i++) rings[i] = gun >= 0 ? _b.AimRings(_b.PreviewShot(gun, _b.Find(who[i]))) : new List<AimRing>();
            StrikeAsk ask = Framed(camera, Math.Max(0, gun), _b.Find(who[0]), rings);
            ask.ByAct = true;
            return ask;
        }


        private static StrikeAsk Framed(StrikeCamera camera, int hand, Unit him, params List<AimRing>[] aimed)
        {
            if (camera == StrikeCamera.None) return null;
            var ask = new StrikeAsk { Camera = camera, Me = _b.Player.Id, Him = him.Id, Hand = hand, Eye = Foot(_b.Player.Pos), Aimed = aimed };
            if (ask.Side) return ask;
            foreach (List<AimRing> rings in aimed)
            {
                if (!ask.High) { if (rings.Count > 0) ask.Add(rings[0].TargetId, rings); continue; }

                for (int i = 0, n; i < rings.Count; i += n)
                {
                    for (n = 1; i + n < rings.Count && rings[i + n].TargetId == rings[i].TargetId;) n++;
                    ask.Add(rings[i].TargetId, rings.GetRange(i, n));
                }
            }
            if (ask.Shoulder && ask.Rings.Count > 0) ask.Eye = FootAt(ask.Rings[0].FromX, ask.Rings[0].FromY);
            return ask;
        }


        private static StrikeAsk FromAbove(StrikeAsk ask)
        {
            StrikeAsk up = Framed(StrikeCamera.High, ask.Hand, _b.Find(ask.Him), ask.Aimed);
            up.Above = true;
            up.ByAct = ask.ByAct;
            up.ByHand.AddRange(ask.ByHand);
            return up;
        }


        private static Vector2? StrikeFaces(int id) { return _strike != null ? _strike.Faces(id) : null; }

        private static void StrikePoints()
        {
            if (_strike == null) return;
            foreach (int id in _strike.Pair)
            {
                FigureActor a = ActorOf(id);
                if (a == null) continue;
                a.Point(Angle(StrikeFaces(id)));
                a.Lower(_talk != null && id == _b.Player.Id);
            }
        }



        private sealed partial class StrikeView
        {
            private const float Apart = 1.28f;
            private const float SideClear = 0.45f;
            private const float Step = 0.14f;

            private float _swing = -1f, _hurt = -1f;
            private bool _steps;
            private float _contact, _stays;

            internal Vector2? Faces(int id)
            {
                bool him = _ask.Rooms != null && id == _ask.Him;
                return (_ask.Side || _ask.Above) && !_ask.Runs && (him || id == _ask.Me) && _stage != Stage.Out ? Chest(PosOf(him ? _ask.Me : _ask.Him)) - Chest(PosOf(id)) : (Vector2?)null;
            }


            internal int[] Pair { get { return _ask.Rooms != null ? new[] { _ask.Me, _ask.Him } : new[] { _ask.Me }; } }


            internal float Left { get { return _stage == Stage.In ? InFor - _t : _stage == Stage.Turn ? TurnFor - _t : 0f; } }


            private Vector3 Along { get { return (Foot(PosOf(_ask.Him)) - _ask.Eye).normalized; } }


            private Vector3 Shift(int id)
            {
                if (!_ask.Side || id != _ask.Me && id != _ask.Him) return Vector3.zero;
                float by = Mathf.Max(0f, Apart - _near0) / 2f;
                return Along * (id == _ask.Me ? -by : by);
            }

            private float _near0;

            private Vector3 FootOf(int id) { return !_ask.Side || id != _ask.Me && id != _ask.Him ? Stands(PosOf(id)) : (id == _ask.Me ? _ask.Eye : Foot(PosOf(id))) + Shift(id); }


            private static bool Fights(StrikeAsk ask, Pos c) { return c == PosOf(ask.Me) || c == PosOf(ask.Him); }


            private Vector3 Moves(Pos c)
            {
                if (c == PosOf(_ask.Him)) return Shift(_ask.Him);
                float step = _steps && _swing >= 0f ? Step * Ease((_swing - _contact) * 12.5f + 1f) * (1f - Ease((_swing - _contact - Mathf.Max(0.16f, _stays)) * 6.25f)) : 0f;
                Vector3 front = _stays > 0f ? Vector3.Cross(Vector3.up, _hold.Right) * 0.08f : Vector3.zero;
                return Shift(_ask.Me) + Along * step + front;
            }

            private Shot3D SideHold()
            {
                Vector3 him = Foot(PosOf(_ask.Him));
                _near0 = Vector3.Distance(_ask.Eye, him);
                Shot3D s = StrikeShots.Beside(_ask.Eye, him, Mathf.Max(Apart, _near0), yaw => Blocked(_ask, yaw), _scene.Scale, _wide);
                return _ask.Rooms == null ? s : StrikeShots.Talk(s, FootOf(_ask.Me), FootOf(_ask.Him), _ask.Rooms.Select(InPane), _scene.Scale);
            }

            private const float TalkUp = 110f, TalkDown = 36f, TalkSide = 40f;


            private Rect InPane(Rect r)
            {
                float k = _pane.sizeDelta.y / 270f, left = _pane.anchoredPosition.x - Win, top = -_pane.anchoredPosition.y - Win;
                return Rect.MinMaxRect((r.xMin + TalkSide - left) / k - _wide / 2f, 135f - (r.yMax - TalkDown - top) / k, (r.xMax - TalkSide - left) / k - _wide / 2f, 135f - (TalkUp - top) / k);
            }


            private bool InTheWay(Pos c, bool prop)
            {
                if (_hold.Far(Foot(c)) < Mathf.Min(_hold.Far(FootOf(_ask.Me)), _hold.Far(FootOf(_ask.Him))) - 0.4f) return true;
                if (Fights(_ask, c)) return prop;
                if (IsWall(c.X, c.Y)) return false;
                float one;
                Vector2 foot = On(_hold, Foot(c), out one);
                return foot.x - one * 0.5f < InPane(_ask.Rooms[0]).xMin && foot.y < InPane(_ask.Rooms[1]).yMin;
            }


            private static float Blocked(StrikeAsk ask, float yaw)
            {
                float a = yaw * Mathf.Deg2Rad, sum = 0f;
                var back = new Vector3(-Mathf.Sin(a), 0f, -Mathf.Cos(a));
                foreach (Vector3 foot in new[] { ask.Eye, Foot(PosOf(ask.Him)) })
                    for (int i = 1; i <= 2; i++)
                    {
                        Pos c = CellAt(foot + back * i);
                        if (!_b.Grid.InBounds(c) || !_b.Grid.Walkable(c) || _b.UnitAt(c) != null && c != PosOf(ask.Me)) sum += 1f / i;
                    }
                return sum;
            }

            private static Pos CellAt(Vector3 p) { return new Pos(Mathf.FloorToInt(p.x), Mathf.FloorToInt(-p.z)); }


            private static float UnderTask(float x, float y)
            {
                var c = new Vector3[4];
                _objective.rectTransform.GetWorldCorners(c);
                Vector3 low = _boxLayer.InverseTransformPoint(c[3]);
                return x < low.x + 8f ? Mathf.Max(y, -low.y + 8f) : y;
            }

            private Vector2 OverHead(int id)
            {
                int n;
                _rows.TryGetValue(id, out n);
                _rows[id] = n + 1;
                return BarOf(_now, id) + new Vector2(0f, 15f + 19f * n);
            }

            private void SideClock(float dt) { if (_swing >= 0f) _swing += dt; if (_hurt >= 0f) _hurt += dt; }


            internal void Swing(bool reaches, float contact, float stays) { if (_fireAt < 0f) _fireAt = 0f; _swing = 0f; _steps = reaches; _contact = contact; _stays = stays; }


            internal void Jolt()
            {
                if (!_ask.Side) return;
                _hurt = 0f;
                BattleView.Shake(0.075f);
            }

            private MuzzlePen _spark;


            private void Shocks()
            {
                ShockFx s = ShockOf(_ask.Him);
                if (s == null || !_ask.Side) return;
                if (_spark == null) _spark = new MuzzlePen(_ink);
                _spark.Mid = On(_now, FootOf(_ask.Him) - Along * WoundOut + Vector3.up * (0.576f * StandsTall(_ask.Him)), out _spark.Cell);
                ShotArt.Shock(_spark, MuzzlePen.Muzzle, s.Age);
            }

            private static float StandsTall(int id) { return (float)_b.SizeOf(_b.Find(id)).Stand; }


            internal void Wound(int id)
            {
                if (!_ask.Side) return;
                Jolt();
                Vector3 at = FootOf(id) - Along * WoundOut + Vector3.up * (0.5f * StandsTall(id));
                var cut = new ShotPath(ShotSpot.Chest(MyCell), ShotSpot.Chest(PosOf(id)));
                _others.Add(new Bullet { Path = cut, Tints = ShotArt.Blood, Cut = true, Pen = new StrikePen(cut, FootOf(_ask.Me) + Vector3.up * 0.85f, at, 1f, cut.To, false, _cell) });
            }

            private float Punch { get { return _hurt < 0f ? 1f : 1f + 0.05f * Ease(_hurt / 0.08f) * (1f - Ease((_hurt - 0.25f) / 0.5f)); } }
        }
    }
}
