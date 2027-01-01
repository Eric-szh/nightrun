using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{
    internal static partial class BattleView
    {


        private static readonly Queue<Action> _warm = new Queue<Action>();
        private static string _warmFor = "";
        private static Pos? _warmFan;
        private static int _turnsLeft;
        private static RectTransform _warmIn;


        private struct WarmShot { internal Pos At; internal int Him, Hand; }

        private static List<WarmShot> WarmShots(StrikeAsk ask)
        {
            var shots = new List<WarmShot>();
            Unit one = PendingTarget();
            if (ask != null && ask.ByHand.Count > 0) foreach (KeyValuePair<int, int> h in ask.ByHand) shots.Add(new WarmShot { At = PosOf(h.Value), Him = h.Value, Hand = h.Key });
            else if (ask != null) foreach (int id in ask.Who()) shots.Add(new WarmShot { At = PosOf(id), Him = id, Hand = -1 });
            else if (_warmFan != null) shots.Add(new WarmShot { At = _warmFan.Value, Him = -1, Hand = -1 });
            else if (one != null) shots.Add(new WarmShot { At = PosOf(one.Id), Him = one.Id, Hand = -1 });
            return shots;
        }


        private static MotionDef StrikeFor(FigureLook look, bool miss, int hand) { bool quick; return look.Strike(miss, hand, _trapMode == SkillPickLight, _trapMode == SkillPickPower, out quick); }


        private static void WarmAsk()
        {
            if (_playing) return;
            _meet = true;
            Func<Pos, BattleAction> to;
            Unit run = _strikeAsk == null && ModSettings.ShoulderCam ? LandingTarget(out to) : null;
            StrikeAsk ask = run != null ? RunAsk(run.Id, _b.Player.Pos) : _strikeAsk;
            List<WarmShot> shots = WarmShots(ask);
            int me = _b.Player.Id;
            float yaw = ask != null ? StrikeView.YawOf(ask) : 0f;
            StrikeMove move = run != null ? _runPick.Move : _strikePick.Move;
            int gun = GunHand();
            WeaponSpec with = gun >= 0 ? _b.WeaponInHand(gun) : null;
            bool quick = false, cuts = ask != null && ask.Side, shoots = !cuts || _trapMode == SkillPickCqb;
            string key = me + "," + _trapMode + "," + _hand + cuts + shoots + "," + PosOf(me) + "," + yaw + "," + gun + "," + (with != null ? with.Id + "," + _b.ModeOf(with).Mode : "") + (ask != null && move.Fades ? "f" : "");
            foreach (WarmShot s in shots) key += "|" + s.Him + "," + s.Hand + "," + s.At;
            if (key == _warmFor) return;
            _warmFor = key;
            _warm.Clear();
            _turnsLeft = 0;
            _warmNew = true;
            if (shots.Count == 0) return;
            if (ask != null)
            {
                float lo, hi;
                if (_strike != null && !_strike.Leaving)
                {
                    _strike.Swings(yaw, out lo, out hi);
                    WarmTurns(lo, hi, false);
                    _turnsLeft = _warm.Count;
                }
                move.Swings(yaw, out lo, out hi);
                WarmTurns(lo, hi, !move.Fades);
            }
            if (_turnsLeft == 0) _turnsLeft = _warm.Count;
            if (_talk != null) return;
            Pos stand = PosOf(me);
            _warm.Enqueue(() => { int x, y, w, h; ShotLitAt(stand, out x, out y, out w, out h); });
            bool volley = shots[0].Hand >= 0;
            if (shoots) _warm.Enqueue(() => Drill(volley));
            FigureActor shooter = ActorOf(me);
            if (cuts && shooter != null)
            {
                int by = shooter.Look.Striker(_hand);
                quick = shooter.Look.Quick(by, _trapMode == SkillPickLight);
                foreach (bool wide in new[] { false, true }) shooter.Warm(_warm, StrikeFor(shooter.Look, wide, by), AngleTo(me, Chest(shots[0].At)), by, yaw);
            }
            foreach (WarmShot s in shots)
                if (shoots && shooter != null && shooter.Look.Fire != null) shooter.Warm(_warm, shooter.Look.Fire, AngleTo(me, FxBody(s.At)), s.Hand, cuts ? yaw : 0f);

            foreach (string slot in new[] { _trapMode == SkillPickPower ? MotionSlots.Shocked : MotionSlots.Hit, MotionSlots.Fall })
                foreach (WarmShot s in shots)
                {
                    FigureActor him = ActorOf(s.Him);
                    MotionDef m = him == null ? null : slot == MotionSlots.Hit ? him.Look.Hit(quick) : him.Look.Motion(slot);
                    if (m == null) continue;
                    double? angle = null;
                    if (slot == MotionSlots.Fall) angle = ShownFacing(_b.Find(s.Him)) == Dir.Left ? 180 : 0;
                    him.Warm(_warm, m, angle, -1, yaw, StrikeView.CrouchIn(_strikeAsk, s.At));
                    if (yaw != 0f) him.Warm(_warm, m, angle, -1, 0f);
                }
        }


        private static void WarmTurns(float lo, float hi, bool board)
        {
            foreach (Unit u in _b.Units)
            {
                FigureActor a = ActorOf(u.Id);
                if (a == null) continue;
                if (board) a.WarmTurn(_warm, lo, hi, null);
                a.WarmTurn(_warm, lo, hi, StrikeView.CrouchIn(_strikeAsk, PosOf(u.Id)));
            }
            foreach (FigureLies body in _objectLayer.GetComponentsInChildren<FigureLies>()) body.WarmTurn(_warm, lo, hi);
        }


        private static Queue<System.Reflection.MethodInfo> _compile;


        private static Queue<System.Reflection.MethodInfo> BattleMethods()
        {
            const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
            var list = new Queue<System.Reflection.MethodInfo>();
            foreach (System.Reflection.MethodInfo[] kind in new[] { typeof(BattleView).GetMethods(all), typeof(StrikeView).GetMethods(all), typeof(BoardScene).GetMethods(all), typeof(FigureActor).GetMethods(all), typeof(FigureLies).GetMethods(all), typeof(Floater).GetMethods(all), typeof(PlaybackTicker).GetMethods(all),
                typeof(AskQueue).GetMethods(all), typeof(DialogBox).GetMethods(all), typeof(ModalBox).GetMethods(all), typeof(UiButton).GetMethods(all), typeof(Ui).GetMethods(all), typeof(PlayScreen).GetMethods(all),
                typeof(DialogDef).GetMethods(all), typeof(BattleTalks).GetMethods(all), typeof(ActDef).GetMethods(all), typeof(AllyRules).GetMethods(all), typeof(Battle).GetMethods(all) })
                foreach (System.Reflection.MethodInfo m in kind)
                    if (!m.IsAbstract && !m.ContainsGenericParameters) list.Enqueue(m);
            return list;
        }


        private static void WarmScene()
        {
            Unit foe = _b.Units.Find(u => !u.IsAlly);
            if (foe == null) return;
            var scene = new BoardScene();
            Shot3D shot = StrikeShots.Shoulder(Foot(_b.Player.Pos), Foot(foe.Pos), scene.Scale);
            scene.Paint(shot, shot, shot, shot);
            bool any; Rect box;
            UnityEngine.Object.Destroy(new StrikeSight(scene.Scene, new Rect(-40f, -40f, 80f, 80f)).Fill(Vector2.zero, 30f, default(AimRing), Vector2.zero, 30f, true, null, out any, out any, out box));
            scene.Drop();
            WarmAim();
        }


        private static void WarmAim()
        {
            int was = _pendTargetId;
            foreach (Unit u in _b.Units)
            {
                _pendTargetId = u.Id;
                Func<Pos, BattleAction> to;
                StrikeAsk ask = PendingTarget() == null ? null : AskStrike() ?? (LandingTarget(out to) != null ? RunAsk(u.Id, _b.Player.Pos) : null);
                if (ask == null) continue;
                DrawAim(_b.Player);
                var view = new StrikeView(ask, new MovePick { Move = StrikeMove.Full });
                view.Rehearse();
                RehearseShot(u.Id);
                Canvas.ForceUpdateCanvases();
                view.Drop();
                break;
            }
            _pendTargetId = was;
            if (ShotgunHandNow())
            {

                Pos? cell = _fanCell;
                bool fan = _fanAim;
                _fanAim = true;
                _fanCell = _b.Units.Find(u => !u.IsAlly).Pos;
                Paint();
                Canvas.ForceUpdateCanvases();
                _fanAim = fan;
                _fanCell = cell;
                Paint();
            }
            else DrawAim(_b.Player);
            Drill(false);
            ShotDrill.Cut(_b, MeleeHand());
        }


        private static void RehearseShot(int him)
        {
            _burstEarly.Add(0);
            ShotBeat(new BattleEvent { Type = EventType.ShotHit, UnitId = _b.Player.Id, TargetId = him }, 0);
            _burstEarly.Clear();
            FxPoint a = FxBody(_b.Player.Pos), to = FxBody(PosOf(him));
            MuzzleAt(_b.Player.Id, _b.Player.Pos, to, -1);
            Fly(a, to);
        }

        private static void Drill(bool volley)
        {
            int gun = GunHand();
            if (gun >= 0 && !BandHandNow()) ShotDrill.Once(_b, gun, volley);
        }

        private static bool _met, _meet;


        private static void WarmTalk()
        {
            foreach (Unit u in _b.Units)
            {
                BattleAction say;
                if (TalkAt(u.Pos, out say) == null) continue;
                _met = true;
                PlayScreen.Asked.Forecast(say);
                NextFrame(DialogBox.Rehearse);
                return;
            }
        }

        private const double WarmFor = 2.0, WarmHurry = 8.0;
        private static bool _warmNew;


        private static bool GunsReady()
        {
            long from = Hitch.Now();
            for (int hand = 0; hand < 2; hand++)
            {
                WeaponSpec w = _b.WeaponInHand(hand);
                if (w == null || !w.IsGun) continue;
                while (!NearFigure.Ready(w)) if (Hitch.Ms(from) >= WarmFor) return false;
            }
            return true;
        }


        private static void WarmTick()
        {
            if (_playing || _b == null || _window == null) return;
            if (_compile == null) _compile = BattleMethods();
            if (ModSettings.ShoulderCam && !GunsReady()) return;
            if (_warmIn != _window && ModSettings.ShoulderCam) { _warmIn = _window; WarmScene(); return; }
            Pos? fan = FanOn() ? FanAimCell() : null;
            if (!fan.Equals(_warmFan)) { _warmFan = fan; WarmAsk(); }
            if (_warmNew) { _warmNew = false; return; }
            if (_compile.Count == 0 && _meet && !_met) { _meet = false; WarmTalk(); return; }
            long from = Hitch.Now();
            double most = (_strike == null || _strike.Waits) && _turnsLeft > 0 ? WarmHurry : WarmFor;
            while (_warm.Count > 0 && Hitch.Ms(from) < most) { _warm.Dequeue()(); if (_turnsLeft > 0) _turnsLeft--; }
            while (_compile.Count > 0 && Hitch.Ms(from) < WarmFor) _compile.Dequeue().MethodHandle.GetFunctionPointer();
        }
    }
}
