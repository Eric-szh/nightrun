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


        internal static void OnCellHover(int x, int y, bool entering)
        {
            if (_b == null || RealInputBlocked) return;
            if (entering) { _hoverX = x; _hoverY = y; }
            else if (_hoverX == x && _hoverY == y) { _hoverX = -1; _hoverY = -1; }
            if (entering && _drag != null) DragTo(new Pos(x, y));
            Refresh(false);
        }


        private static string CorridorTask()
        {
            foreach (Door d in _b.Doors)
                if (KeyCards.IsGateDept(d.CardDept) && !d.Open) return Loc.T(KeyCards.PassMissing(_b, d) ? "nightrun.security.door_locked" : "nightrun.gate.obj_corridor");
            return Loc.T("nightrun.battle.obj_corridor");
        }


        private static List<Action> _late = new List<Action>(), _lateNow = new List<Action>();
        private static void NextFrame(Action a) { if (!_late.Contains(a)) _late.Add(a); }


        internal static void RunLate()
        {
            foreach (Action a in _lateNow) ProbeLog.Try("上一帧推过来的", a);
            _lateNow.Clear();
            List<Action> next = _late; _late = _lateNow; _lateNow = next;
        }


        internal static void LateFrame(float dt)
        {
            ProbeLog.Try("重画", PaintDue);
            RunLate();
            ProbeLog.Try("越肩", () => StrikeTick(dt));
            _justAsked = false;
        }









        internal static void OnIconEnter(int x, int y, string tip, float tipX, float tipY, bool dev = false)
        {
            if (_b == null || (RealInputBlocked && !dev)) return;
            if (_redrawDue || _restDue) PaintNow(false);
            if (FanOn())
            {
                OnStatusHover(tip, tipX, tipY, dev);
                if (_hoverX == x && _hoverY == y) return;
                _hoverX = x; _hoverY = y;
                Refresh(false);
                return;
            }
            if (_hoverX >= 0) { _hoverX = -1; _hoverY = -1; PaintNow(false); }
            OnStatusHover(tip, tipX, tipY, dev);
        }


        internal static void OnIconExit(int x, int y)
        {
            if (_b == null || RealInputBlocked) return;
            OnStatusHover(null, 0f, 0f);
            if (FanOn() && _hoverX == x && _hoverY == y) { _hoverX = -1; _hoverY = -1; Refresh(false); }
        }


        internal static bool DevIconEnter(Unit u)
        {
            if (u == null) return false;
            foreach (HeadIcon h in _headIcons)
                if (h.Cell == u.Pos && !string.IsNullOrEmpty(h.Tip)) { Rect r = HeadPut(h.Id, new Rect(h.X, h.Y, h.W, h.H)); OnIconEnter(h.Cell.X, h.Cell.Y, h.Tip, r.center.x, r.y, true); return true; }
            return false;
        }


        internal static bool DevIconEnterText(Unit u, string has)
        {
            if (u == null) return false;

            foreach (KeyValuePair<int, StatusIcon> h in _devHead)
                if (h.Key == u.Id && h.Value != null && h.Value.Tip != null && h.Value.Tip.Contains(has)) { Vector2 p = HeadAnchor(h.Value); OnIconEnter(h.Value.X, h.Value.Y, h.Value.Tip, p.x, p.y, true); return true; }
            return false;
        }


        internal static Pos? DevHoverPos { get { return _hoverX >= 0 ? new Pos(_hoverX, _hoverY) : (Pos?)null; } }

        private static float _cellTick;




        internal static void CellTick(float dt)
        {
            if (!PlayScreen.Fighting) return;
            _cellTick += dt;
            if (_cellTick < 0.25f) return;
            _cellTick = 0f;
            if (RunSession.ResyncHandCells()) Refresh(true);
        }





        private static bool _redrawDue, _sceneDue;
        private static bool _restDue;
        private static bool _justAsked;
        private static float _pressedAt;
        private static bool _stepped;


        private static void Refresh(bool scene)
        {
            _justAsked |= !_redrawDue;
            _redrawDue = true;
            _sceneDue |= scene;
        }


        private static bool Redrawing { get { return _redrawDue || _restDue || _rebuildDue; } }


        private static void PaintDue()
        {
            bool now = !_justAsked, stepped = _stepped;
            _stepped = false;
            if (_b == null || _holder == null || _tints == null) return;
            BaseInput mouse = EventSystem.current.currentInputModule.input;
            if (mouse.GetMouseButtonDown(0) || mouse.GetMouseButtonDown(1)) _pressedAt = Time.unscaledTime;
            if (!_playing && (mouse.GetMouseButton(0) || mouse.GetMouseButton(1)) && Time.unscaledTime - _pressedAt < 0.25f) return;
            if (_sceneDue && now) { _sceneDue = false; _rebuildDue = true; }
            bool turned = stepped && _drawnVersion != PlayScreen.Version;
            if (turned || _rebuildDue && (stepped || !_playing))
            {
                _tintsDue |= turned;
                RebuildObjects();
                if (_strike != null) _strike.Rest(1);
                return;
            }
            if (_restDue) { PaintRest(); return; }
            if (_redrawDue && now) { PaintGround(); return; }
            if (!now || !_playing) return;
            if (_tintsDue && (_strike == null || !_strike.Still))
            {
                _tintsDue = false;
                ProbeLog.Try("播放中重画底色", () => DrawTints(_b.Player));
                ProbeLog.Try("播放中重画头顶状态", () => DrawStatus(_b.Player));
            }
            ProbeLog.Try("播放中重画右栏、警觉条、顶栏", FollowPlay);
        }


        private static void PaintNow(bool scene)
        {
            if (_b == null || _holder == null || _tints == null) return;
            if (scene || _sceneDue || _rebuildDue) RebuildObjects();
            Paint();
            HpAimDue();
        }


        private static void Paint() { PaintGround(); PaintRest(); }


        private static void PaintGround()
        {
            _redrawDue = _tintsDue = false;
            _restDue = true;
            long hitchT0 = Hitch.Now();

            ProbeLog.Try("槽里的电池变了就重读", () => RunSession.ResyncHandCells());

            BagDock.Hold("target", _targetId >= 0 && !_b.IsOver);

            ClipFloaters();
            Floater.Icons = HeadIconRects;
            Floater.Around = SpotsAround;
            long part = Hitch.Now();
            DrawTints(_b.Player);
            Hitch.Add(Hitch.Tints, part);
            Hitch.Add(Hitch.Redraw, hitchT0);
        }


        private static void PaintRest()
        {
            _restDue = false;
            long hitchT0 = Hitch.Now(), part = hitchT0;
            Unit p = _b.Player;
            _kickAdd[0] = _kickAdd[1] = 0;
            _recoilAim[0] = _recoilAim[1] = false;
            StrikeDecide();
            DrawAim(p);
            HeroPoints();
            Hitch.Add(Hitch.Aim, part); part = Hitch.Now();
            DrawStatus(p);
            if (!_b.IsOver) DrawHeadHovers();
            Hitch.Add(Hitch.Heads, part); part = Hitch.Now();
            if (!_playing) SettleHand();
            DrawSide();
            MeBarSet(p);
            Hitch.Add(Hitch.Side, part); part = Hitch.Now();
            DrawAlertBar();
            DrawTopLine();
            DrawSquad();
            _drawnFor = PlayScreen.Version;

            bool canLeave = false;
            if (!_playing) canLeave = DrawBarButtons();
            else if (!_barDrawn) using (PlayScreen.Before()) DrawBarButtons();
            if (_thinking) SetBtn(_btnEnd, Loc.T("nightrun.battle.btn_no_wait"), true, true);
            else SetBtn(_btnEnd, Loc.T("nightrun.battle.btn_end"), true, _playing ? _fast : _endArmed || (SquadSpent() && !(canLeave && _b.ObjectiveDone)));

            SetBtn(_btnIntent, Loc.T("nightrun.battle.btn_intent"), true, _showAllIntents);


            Unit facing = Target();

            bool tipping = DrawBtnTip();
            ShowSay(tipping ? ""
                : !string.IsNullOrEmpty(_hint) ? _hint
                : facing != null ? (facing.Body == BodyState.Bleeding ? Loc.T("nightrun.battle.hint_picked_bandage", Name(facing.Id)) : Loc.T("nightrun.battle.hint_picked_give", Name(facing.Id)))
                : "");

            UpdateLogText();
            ProbeLog.Try("拆解盘跟着画", () => LockWindow.Sync(_b));
            CheatTick();
            LearnTick();
            StrikeRefresh();
            Hitch.Add(Hitch.Rest, part);
            Hitch.Add(Hitch.Redraw, hitchT0);
        }


        private static int _drawnFor;

        private static bool _barDrawn;


        private static void FollowPlay()
        {
            if (_drawnFor == PlayScreen.Version) return;
            _drawnFor = PlayScreen.Version;
            long t0 = Hitch.Now();
            DrawSide();
            Hitch.Add(Hitch.Side, t0);
            DrawAlertBar();
            DrawTopLine();
        }


        private static void DrawTopLine()
        {


            string task = _b.Corridor ? CorridorTask()
                        : _b.Objective == RoomObjective.Fetch ? Loc.T("nightrun.battle.obj_fetch")
                        : _b.Objective == RoomObjective.Sneak ? Loc.T("nightrun.battle.obj_sneak")
                        : _b.Objective == RoomObjective.Trade ? Loc.T("nightrun.battle.obj_trade")
                        : Loc.T("nightrun.battle.obj_clear");

            bool fair = _b.Units.Exists(u => !u.IsAlly) && _b.Units.TrueForAll(u => u.IsAlly || StandingPeople.Of(u.Kind) != null);
            _objective.text = fair ? Loc.T("nightrun.battle.objective_line", _title, "") : _b.ObjectiveDone ? Loc.T("nightrun.battle.objective_line_done", _title, task) : Loc.T("nightrun.battle.objective_line", _title, task);
            int waiting = _b.RatsInHoles;
            if (_b.KingsAlive) waiting = 0;
            _round.text = waiting > 0 ? Loc.T("nightrun.battle.round_waiting", waiting, _b.Round) : Loc.T("nightrun.battle.round", _b.Round);
        }


        private static readonly Dictionary<string, string[]> BarFaces = new Dictionary<string, string[]>
        {
            { "button:move", new[] { "nr_icon_move", "nightrun.battle.btn_move" } },
            { "button:fire", new[] { "nr_icon_fire", "nightrun.battle.btn_attack" } },
            { "button:charge", new[] { "nr_icon_act_charge", "nightrun.battle.btn_charge" } },
            { "button:aim", new[] { "nr_icon_aim", "nightrun.battle.btn_aim" } },
            { "button:undo", new[] { "nr_icon_undo", "nightrun.battle.btn_undo" } },
            { "button:intents", new[] { "nr_icon_intent", "nightrun.battle.btn_intent" } },
            { "button:end", new[] { "nr_icon_end", "nightrun.battle.btn_end" } },
        };

        private static string IconOf(string button) { return BarFaces[button][0]; }
        private static string WordOf(string button) { return Loc.T(BarFaces[button][1]); }


        private static bool BarUsable(string button)
        {
            string why;
            switch (button)
            {
                case "button:move": return !_b.IsOver && _b.MoveReachNow > 0;

                case "button:fire": return !BoltBlocksFire() && !BandBlocksFire() && (AnyFoeInSights() || !_b.IsOver && ShotgunHandNow());
                case "button:charge": return !_b.IsOver && ChargeWhy() == null;
                case "button:aim": return CanDo(BattleAction.Aim(_hand), out why);
                case "button:undo": return _b.CanUndoMove;
                default: return true;
            }
        }


        private static bool DrawBarButtons()
        {
            _barDrawn = true;
            Unit p = _b.Player;
            string why;
            bool canLeave = CanDo(BattleAction.Leave(), out why);

            SetBtn(_btnMove, WordOf("button:move"), BarUsable("button:move"), _pendMove || _moveMode);

            SetBtn(_btnFire, WordOf("button:fire"), BarUsable("button:fire"), PendingTarget() != null || FanOn());
            bool chargeOn = _trapMode == SkillPickCharge;
            SetBtn(_btnCharge, WordOf("button:charge"), !_b.IsOver && chargeOn || BarUsable("button:charge"), chargeOn);
            SetBtn(_btnAim, WordOf("button:aim"), BarUsable("button:aim"), false);
            SetBtn(_btnBreathe, Loc.T("nightrun.skill.breathe"), !_b.IsOver && SkillWhy(SkillRow.Breathe) == null, false);
            DrawSkillButtons();
            AskSquad();
            DrawAllyBar();
            DrawActStates();
            SetBtn(_btnUndo, WordOf("button:undo"), BarUsable("button:undo"), false);

            bool reportRed = !_b.IsOver && _b.Reporters().Count > 0;
            if (_btnLeave != null)
            {
                Color? red = reportRed ? Ui.Bad : (Color?)null;
                _btnLeave.IconOn = red; _btnLeave.PrimaryBg = red;
            }
            SetBtn(_btnLeave, Loc.T("nightrun.battle.btn_leave"), canLeave, canLeave && (_b.ObjectiveDone || (reportRed && _leaveArmed)));
            if (_btnShed != null)
            {
                string shedWhy;
                SetBtn(_btnShed, Loc.T("nightrun.battle.btn_shed"), !_b.IsOver && CanDo(BattleAction.Shed(), out shedWhy), false);
            }
            return canLeave;
        }



        private static void DrawTints(Unit p)
        {
            p = _b.Player;
            Grid g = _b.Grid;


            var reach = new HashSet<Pos>();
            var reach2 = new HashSet<Pos>();

            if (!_b.IsOver && !_playing && _b.MoveReachNow > 0)
            {
                foreach (Pos c in _b.ReachableCells(_b.MoveReachNow)) reach.Add(c);
                if (_b.ApAfterMoves(p, 2) >= 0)
                    foreach (Pos c in _b.ReachableTwoMoves()) reach2.Add(c);
            }




            var threat = new HashSet<Pos>();
            var land = new HashSet<Pos>();
            if (!_playing)
            {

                foreach (Unit eu in _b.Units)
                {
                    if (eu.IsAlly || eu.Down || eu.Gun == null || eu.Intent.Card == CardKind.None || _b.AttackBroken(eu)) continue;
                    ShotPreview ev = _b.PreviewEnemyShot(eu);
                    if (ev.Grenade && ev.LandCells != null && ev.LandCells.Count > 1) foreach (Pos c in ev.LandCells) land.Add(c);
                }
                foreach (Unit u in _b.Units)


                    if (!u.IsAlly && !u.Down && IntentShown(u) && (u.Intent.Kind == IntentKind.Sweep || u.Intent.Kind == IntentKind.Charge || u.Intent.Kind == IntentKind.Zone || u.Intent.Kind == IntentKind.Throw))
                        foreach (Pos c in _b.IntentCells(u)) { if (IntroCellOn(u, c)) threat.Add(c); }
                foreach (Hole h in _b.Holes) if (h.Pending) threat.Add(h.Pos);
            }
            var cardReach = new HashSet<Pos>();
            var cardRing = new HashSet<Pos>();
            var cardWind = new HashSet<Pos>();
            CardTints(cardReach, cardRing, cardWind);
            DevTintReach = cardReach.Count; DevTintRing = cardRing.Count; DevTintWindUp = cardWind.Count; DevTintThreat = threat.Count;



            var vision = new HashSet<Pos>();
            var hoveredVision = new HashSet<Pos>();
            Unit onlyWatcher = HoveredWatcher();

            Pos lureAt;
            Unit lured = LurePreview(out lureAt);
            foreach (Unit u in _b.Units)

                if (!u.IsAlly && !u.Down && (u.Mood == Mood.Unaware || u.Mood == Mood.Pacified || u.Mood == Mood.Challenging))
                    foreach (Pos c in u == lured ? _b.VisionIfFacing(u, DirUtil.Toward(u.Pos, lureAt, u.Facing)) : _b.VisionOf(u))
                    { vision.Add(c); if (u == onlyWatcher || u == lured) hoveredVision.Add(c); }

            HashSet<Pos> flashed;
            HashSet<Pos> blast = ThrowPreview(out flashed);
            PopperTint(blast, flashed);

            var fan = new HashSet<Pos>();
            var fanPeople = new HashSet<Pos>();
            ShotPreview fv;
            bool rings = false;
            Pos ringAt = new Pos(0, 0);
            if (FanPreview(out fv))
            {
                foreach (Pos c in fv.FanCells) fan.Add(c);
                if (fv.Fan != null) foreach (FanHit f in fv.Fan) if (!f.Shielded) fanPeople.Add(f.Pos);
                if (fv.Grenade)
                {
                    if (fv.LandCells != null && fv.LandCells.Count > 1) foreach (Pos c in fv.LandCells) land.Add(c);
                    rings = fv.GrenadeKind == AmmoKind.Standard || fv.GrenadeKind == AmmoKind.NonLethal;
                    ringAt = fv.Aim;
                }
            }
            DevLandShown = land.Count;
            BandTint(fan, fanPeople);
            DevFanShown = fan.Count;
            List<Pos> lit = _hoverX >= 0 ? PoolsState.Span(_b, new Pos(_hoverX, _hoverY)) : null;
            Dictionary<Pos, Color> pools = PoolTints();
            HashSet<Pos> trapCells = TrapCells();
            HashSet<Pos> ramCone = RamConeShown();
            HashSet<Pos> erStand, erSee;
            ErraticShown(out erStand, out erSee);
            Unit target = Target();
            for (int y = 0; y < g.H; y++)
            {
                for (int x = 0; x < g.W; x++)
                {
                    Image tint = _tints[x, y];
                    if (tint == null) continue;
                    Pos c = new Pos(x, y);
                    Color col = TintNone;
                    if (g.Get(c) == Terrain.Floor)
                    {
                        if (c == _b.Entry || (_b.HasExit && c == _b.Exit)) col = TintDoorway;
                        if (vision.Contains(c)) col = hoveredVision.Contains(c) ? TintVisionHovered : TintVision;
                        if (erSee.Contains(c) && !vision.Contains(c)) col = TintErraticSee;
                        if (erStand.Contains(c)) col = TintErraticStand;
                        if (cardRing.Contains(c)) col = TintCardRing;
                        if (cardReach.Contains(c)) col = TintCardReach;
                        if (cardWind.Contains(c)) col = TintWindUp;
                        if (threat.Contains(c)) col = TintThreat;
                        if (_b.SmokeAt(c)) col = TintSmoke;
                        if (blast.Contains(c)) col = flashed.Contains(c) ? TintThreat : TintBlast;
                    }
                    if (fan.Contains(c)) col = fanPeople.Contains(c) ? TintThreat : TintBlast;
                    if (rings && fan.Contains(c) && !fanPeople.Contains(c))
                    {
                        int ring = Battle.GrenadeRing(ringAt, c);
                        col = new Color(col.r, col.g, col.b, col.a * (ring == 0 ? 1.4f : ring == 1 ? 1.0f : 0.6f));
                    }
                    if (land.Contains(c)) col = Color.Lerp(col, TintLand, 0.5f);
                    if (pools.TryGetValue(c, out Color poolCol)) col = PoolOver(col, poolCol);
                    Color? trapCol = TrapTint(c, trapCells);
                    if (trapCol.HasValue) col = trapCol.Value;
                    if (ramCone.Contains(c)) col = _b.UnitAt(c) != null && !_b.UnitAt(c).Down ? TintThreat : TintBlast;
                    if (target != null && c == target.Pos) col = TintTarget;
                    if (_pendMove && c == _pendMovePos) col = TintTarget;
                    if (IntroBareCell(c)) col = TintNone;
                    else if (lit != null && lit.Contains(c)) col = new Color(Mathf.Lerp(col.r, 1f, 0.5f), Mathf.Lerp(col.g, 1f, 0.5f), Mathf.Lerp(col.b, 1f, 0.5f), col.a + 0.16f);
                    tint.color = col;
                }
            }
            TintActPick();
            DrawRange(p, reach, reach2);
        }
    }
}
