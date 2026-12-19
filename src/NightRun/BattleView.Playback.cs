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


        private static bool Animated(EventType t)
        {
            switch (t)
            {
                case EventType.Moved: case EventType.MeleeHit: case EventType.MeleeMiss: case EventType.ShotHit: case EventType.ShotMiss:
                case EventType.ZapHit: case EventType.ZapMiss:
                case EventType.EnemyHit: case EventType.EnemyMiss: case EventType.Damaged: case EventType.ArmorHit: case EventType.TempSoak: case EventType.LinerSoak: case EventType.BleedTick:
                case EventType.UnitDown: case EventType.PlayerDown: case EventType.Emerged:
                case EventType.Surrendered: case EventType.Fled:

                case EventType.EnemyShotHit: case EventType.EnemyShotMiss: case EventType.EnemyShotVoid:
                case EventType.EnemyJammed: case EventType.EnemyJamCleared: case EventType.EnemyReloaded: case EventType.EnemyMisfire: case EventType.Misfire:
                case EventType.Shouted: case EventType.Warned: case EventType.Noise: case EventType.HeardNoise:

                case EventType.Jammed: case EventType.TurnedHostile: case EventType.Challenged:

                case EventType.AlarmRun: case EventType.AlarmRung: case EventType.Reinforced: case EventType.AlarmCut:
                case EventType.Returned:
                case EventType.LedgerSpawned:

                case EventType.Reacted: case EventType.Countered: case EventType.TrapSprung: case EventType.EnemyThrown:

                case EventType.DualShot: case EventType.DualStrike: case EventType.CqbStep: case EventType.Pried: case EventType.Crashed:
                case EventType.Knocked:
                case EventType.KickedBack:
                case EventType.HandShot: case EventType.HandThorn:
                case EventType.ShotgunBlast:
                case EventType.GrenadeBlast:
                case EventType.BandShot:

                case EventType.Stole: case EventType.Escaped: case EventType.Pushed: case EventType.Hobbled: case EventType.WindUpBroken:
                case EventType.Junk: case EventType.Rallied:
                case EventType.CarrierLeft:
                case EventType.ShutterRaised: case EventType.ShutterLowered:
                case EventType.ShuttersFlipped:
                case EventType.DoorOrdered:
                case EventType.Thrown: case EventType.Lured:
                case EventType.HardCardFx:
                    return true;
                default: return false;
            }
        }








        private static void StartPlayback()
        {
            if (!NRD.DirectorHost.Native)
            {
                StartPlaybackBase();
                return;
            }
            NRD.AttackPlayback.Before(_b);
            StartPlaybackBase();
        }

        private static void StartPlaybackBase()
        {
            _queue.Clear();
            FeelPlaybackStart();
            bool preHp = _preHpSet;
            _preHpSet = false;
            bool any = false;
            for (; _eventsShown < _b.Events.Count; _eventsShown++)
            {
                BattleEvent e = _b.Events[_eventsShown];
                _queue.Add(e);
                if (Animated(e.Type)) any = true;
            }

            ReorderBursts();
            GruntBatch();
            if (!any || _fxLayer == null)
            {


                bool turn = false;
                foreach (BattleEvent e in _queue)
                {
                    Note(e);
                    if (_fxLayer == null) continue;

                    BattleEvent fe = e;
                    ProbeLog.Try("动效", () => FeelBeat(fe, -1));
                    if (e.Type == EventType.RoundStart) turn = true;
                    if (e.Type == EventType.Aimed) Floater.Spawn(_fxLayer, Chest(_b.Player.Pos), Loc.T("nightrun.battle.float_aimed"), Ui.Warn, _cell);
                    else if (e.Type == EventType.AimLost) Floater.Spawn(_fxLayer, Chest(_b.Player.Pos), Loc.T("nightrun.battle.float_aim_lost"), Ui.Dim, _cell);
                    else if (e.Type == EventType.BleedStart) Floater.Spawn(_fxLayer, Chest(PosOf(e.UnitId)), Loc.T("nightrun.battle.float_bleed"), Ui.Bad, _cell);
                    else ItemFloat(e);
                }
                _queue.Clear();
                if (turn && !_b.IsOver) Banner(true);
                return;
            }
            if (_queue.Exists(e => e.Type == EventType.RoundStart)) Banner(false);

            _visPos.Clear(); _visHp.Clear(); _visAr.Clear(); _visTemp.Clear(); _visHidden.Clear(); _visStanding.Clear();
            _visAlarmPending = false;
            _visTrapArmed.Clear();
            _reactGunHand = -1;
            _dualHand = -1;
            _strikeHand = -1;
            foreach (Unit u in _b.Units) { _visPos[u.Id] = u.Pos; _visHp[u.Id] = u.Hp; _visAr[u.Id] = Battle.ArmorDurOf(u); _visTemp[u.Id] = Battle.TempOf(u); }
            for (int i = _queue.Count - 1; i >= 0; i--)
            {
                BattleEvent e = _queue[i];
                if (e.Type == EventType.Moved) _visPos[e.UnitId] = e.From;
                else if ((e.Type == EventType.Pried || e.Type == EventType.Knocked) && e.Amount == 0) _visPos[e.TargetId] = e.From;
                else if (e.Type == EventType.Pushed && e.Amount == 0) _visPos[e.TargetId] = e.From;
                else if (e.Type == EventType.KickedBack && (e.Amount & 1) == 0) _visPos[e.UnitId] = e.From;
                else if (e.Type == EventType.Escaped || e.Type == EventType.CarrierLeft) _visStanding.Add(e.UnitId);
                else if (e.Type == EventType.Damaged && e.Amount > 0) _visHp[e.UnitId] = Hp(e.UnitId) + e.Amount;
                else if (e.Type == EventType.ArmorHit || e.Type == EventType.LinerSoak) _visAr[e.UnitId] = Ar(e.UnitId) + e.Amount;
                else if (e.Type == EventType.TempSoak) _visTemp[e.UnitId] = Temp(e.UnitId) + e.Amount;
                else if (e.Type == EventType.Dressed) _visTemp[e.UnitId] = e.TargetId;
                else if (e.Type == EventType.BleedTick) _visHp[e.UnitId] = Hp(e.UnitId) + e.Amount;
                else if (e.Type == EventType.Healed) _visHp[e.UnitId] = Math.Max(0, Hp(e.UnitId) - e.Amount);
                else if (e.Type == EventType.Emerged || e.Type == EventType.Reinforced || e.Type == EventType.Returned || e.Type == EventType.LedgerSpawned) _visHidden.Add(e.UnitId);
                else if (e.Type == EventType.AlarmRung) _visAlarmPending = true;
                else if (e.Type == EventType.TrapSprung) _visTrapArmed.Add(e.To);
                else if (e.Type == EventType.UnitDown || e.Type == EventType.PlayerDown) _visStanding.Add(e.Type == EventType.PlayerDown ? _b.Player.Id : e.UnitId);

                else if (e.Type == EventType.Surrendered) _visStanding.Add(e.UnitId);
            }

            if (preHp)
                foreach (Unit u in _b.Units)
                {
                    int before;
                    if (_preHp.TryGetValue(u.Id, out before)) _visHp[u.Id] = before;
                }
            HoldFacing(preHp);
            MarkSneakHits();
            DevPlayStartHp.Clear();
            foreach (KeyValuePair<int, int> kv in _visHp) DevPlayStartHp[kv.Key] = kv.Value;
            StartAlertPlayback(preHp);
            StartShutterPlayback(preHp);
            _playing = true;
            _queueAt = 0;
            _wait = 0f;
            _landAt.Clear(); _landEnd = -1;
            _tailWait =_queue.Exists(e => e.Type == EventType.RoundStart);
            _tailClock = 0f;
            ClearBeat();
            Clear(_aimLayer);
            Clear(_boxLayer);
            DrawTints(_b.Player);
            DropPickedLook();
            Step(0f);
        }





        private static void DropPickedLook()
        {
            if (_hintText != null) _hintText.text = _hint ?? "";
            Raise(_btnFire);
            Raise(_btnMove);
            Raise(_btnCharge);
            foreach (KeyValuePair<SkillRow, UiButton> kv in _skillBtns) Raise(kv.Value);
        }

        private static void Raise(UiButton b)
        {
            if (b == null || !b.Primary) return;
            b.Primary = false;
            b.Apply();
        }





        private static void HoldFacing(bool pre)
        {
            _visFacing.Clear();
            if (!pre) return;
            foreach (Unit u in _b.Units)
            {
                Dir was;
                if (u.IsAlly || !_preFacing.TryGetValue(u.Id, out was) || was == u.Facing) continue;
                int i = _queue.FindIndex(e => e.UnitId == u.Id && (e.Type == EventType.Moved || e.Type == EventType.UnitDown || IsAlert(e)));
                if (i >= 0 && _queue[i].Type != EventType.Moved) _visFacing[u.Id] = was;
            }
        }


        private static void MarkSneakHits()
        {
            _sneakHits.Clear();
            var pending = new HashSet<int>();
            for (int i = 0; i < _queue.Count; i++)
            {
                BattleEvent e = _queue[i];
                if (e.Type == EventType.SneakAttack) pending.Add(e.TargetId);
                else if (e.Type == EventType.ShotMiss) pending.Remove(e.TargetId);
                else if (e.Type == EventType.Damaged && pending.Remove(e.UnitId)) _sneakHits.Add(i);
            }
        }


        private static string SneakWord(bool sneak, string text)
        {
            if (!sneak) return text;
            string s = Loc.T("nightrun.battle.float_sneak", text);
            DevSneakFloat = s;
            return s;
        }


        internal static string DevSneakFloat;


        internal static Dir DevShownFacing(Unit u) { return ShownFacing(u); }

        private static int Hp(int id) { int h; return _visHp.TryGetValue(id, out h) ? h : 0; }
        private static int Ar(int id) { int h; return _visAr.TryGetValue(id, out h) ? h : 0; }
        private static int Temp(int id) { int h; return _visTemp.TryGetValue(id, out h) ? h : 0; }

        private static bool ArmorNote(EventType t) { return t == EventType.ArmorHit || t == EventType.TempSoak || t == EventType.LinerSoak; }


        internal static readonly Dictionary<int, int> DevPlayStartHp = new Dictionary<int, int>();


        private static void SnapHp()
        {
            _preHp.Clear();
            _preFacing.Clear();
            _preHpSet = false;
            if (_b == null) return;
            foreach (Unit u in _b.Units) { _preHp[u.Id] = u.Hp; _preFacing[u.Id] = u.Facing; }
            SnapShutters();
            _preHpSet = true;
            SnapAlert();
        }


        private static void ItemFloat(BattleEvent e)
        {
            if (_fxLayer == null || _b == null) return;
            switch (e.Type)
            {
                case EventType.ItemUsed: Floater.Spawn(_fxLayer, Chest(_b.Player.Pos), ItemKinds.Name((ItemKind)e.Amount), Ui.Good, _cell); break;
                case EventType.Dosed: Floater.Spawn(_fxLayer, Chest(_b.Player.Pos), DoseName(e.Amount), Ui.Good, _cell); break;
                case EventType.Thrown: if (!FeelOn) Floater.Spawn(_fxLayer, Center(e.To), ItemKinds.Name((ItemKind)e.Amount), Ui.Warn, _cell); break;
                case EventType.Flashed: Floater.Spawn(_fxLayer, Chest(PosOf(e.UnitId)), Loc.T("nightrun.battle.float_flashed"), Ui.Warn, _cell); break;
                case EventType.SmokeGone: Floater.Spawn(_fxLayer, Center(e.From), Loc.T("nightrun.battle.float_smoke_gone"), Ui.Dim, _cell); break;
                default: SkillFloat(e); break;
            }
        }

        private static void ClearBeat() { _beatMoveId = _beatLungeId = _beatShakeId = _beatGnawId = -1; _beatMoveCells = 0; _beatMovePath = null; }







        private static List<Pos> WalkPath(int moverId, Pos from, Pos to, int steps)
        {
            if (_b == null || steps <= 0 || from == to) return null;
            Grid g = _b.Grid;
            if (!g.InBounds(from) || !g.InBounds(to)) return null;
            if (steps == 1) return g.Distance(from, to) == 1 ? new List<Pos> { from, to } : null;
            Func<Pos, bool> blocked = q =>
            {
                if (q == to) return false;
                if (ShownClosedAt(q) || _b.AlarmBlocks(q)) return true;
                foreach (Unit o in _b.Units)
                {
                    if (o.Id == moverId || _visHidden.Contains(o.Id)) continue;
                    if (o.Down && !o.Captive && !_visStanding.Contains(o.Id)) continue;
                    if (PosOf(o.Id) == q) return true;
                }
                return false;
            };
            var tries = new List<Func<Pos, bool>>();
            if (moverId == _b.Player.Id)
            {

                var watched = new HashSet<Pos>();
                foreach (Unit u in _b.Units)
                    if (!u.IsAlly && !u.Down && u.Mood == Mood.Unaware)
                        foreach (Pos c in _b.VisionOf(u)) watched.Add(c);
                if (watched.Count > 0) tries.Add(q => blocked(q) || (watched.Contains(q) && q != to));
            }
            tries.Add(blocked);
            int ti = g.Index(to);
            foreach (Func<Pos, bool> bl in tries)
            {
                int[] parent = new int[g.Count];
                int[] dist = g.Flood(from, bl, steps, parent);
                if (dist[ti] != steps) continue;
                var path = new List<Pos>();
                int start = g.Index(from);
                for (int i = ti; i != start && path.Count <= g.Count; i = parent[i]) path.Add(g.At(i));
                path.Add(from);
                path.Reverse();
                if (path.Count == steps + 1) return path;
            }

            int[] back = g.Flood(to, blocked, steps, null);
            if (back[g.Index(from)] >= 0)
            {
                var walk = new List<Pos> { from };
                var seen = new HashSet<Pos> { from };
                if (Dfs(g, blocked, back, to, steps, walk, seen)) return walk;
            }

            var open = new int[g.Count];
            int[] far = g.Flood(from, q => q != to && (ShownClosedAt(q) || _b.AlarmBlocks(q)), g.Count, open);
            if (far[ti] < 0) { DevWalkStraight++; return null; }
            var around = new List<Pos> { from };
            for (int i = ti; i != g.Index(from) && around.Count <= g.Count; i = open[i]) around.Insert(1, g.At(i));
            return around;
        }


        internal static int DevWalkStraight;

        private static bool Dfs(Grid g, Func<Pos, bool> blocked, int[] back, Pos to, int left, List<Pos> walk, HashSet<Pos> seen)
        {
            Pos at = walk[walk.Count - 1];
            if (left == 0) return at == to;
            foreach (Pos d in g.Steps)
            {
                Pos n = at + d;
                if (!g.InBounds(n) || !g.Walkable(n) || seen.Contains(n) || blocked(n)) continue;
                int bd = back[g.Index(n)];
                if (bd < 0 || bd > left - 1 || ((left - 1 - bd) & 1) != 0) continue;
                walk.Add(n); seen.Add(n);
                if (Dfs(g, blocked, back, to, left - 1, walk, seen)) return true;
                walk.RemoveAt(walk.Count - 1); seen.Remove(n);
            }
            return false;
        }






        private static List<Pos> StraightenWalk(int moverId, List<Pos> path)
        {
            if (path == null || path.Count <= 2 || _b == null) return path;
            Pos dest = path[path.Count - 1];
            var outp = new List<Pos> { path[0] };
            int a = 0;
            while (a < path.Count - 1)
            {
                int b = path.Count - 1;
                while (b > a + 1 && !ClearRun(moverId, path[a], path[b], dest)) b--;
                outp.Add(path[b]);
                a = b;
            }
            return outp;
        }

        private static bool ClearRun(int moverId, Pos p, Pos q, Pos dest)
        {
            Grid g = _b.Grid;
            const float half = 0.3f;
            float dx = q.X - p.X, dy = q.Y - p.Y;
            int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * 8f));
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                float cx = p.X + 0.5f + dx * t, cy = p.Y + 0.5f + dy * t;
                int x0 = Mathf.FloorToInt(cx - half), x1 = Mathf.FloorToInt(cx + half - 0.001f);
                int y0 = Mathf.FloorToInt(cy - half), y1 = Mathf.FloorToInt(cy + half - 0.001f);
                for (int x = x0; x <= x1; x++)
                    for (int y = y0; y <= y1; y++)
                    {
                        var c = new Pos(x, y);
                        if (!g.InBounds(c) || !g.Walkable(c) || ShownClosedAt(c) || _b.AlarmBlocks(c)) return false;
                        if (c == p || c == dest) continue;
                        foreach (Unit o in _b.Units)
                        {
                            if (o.Id == moverId || _visHidden.Contains(o.Id)) continue;
                            if (o.Down && !o.Captive && !_visStanding.Contains(o.Id)) continue;
                            if (PosOf(o.Id) == c) return false;
                        }
                    }
            }
            return true;
        }


        internal static List<Pos> DevWalkPath(int moverId, Pos from, Pos to, int steps) { return WalkPath(moverId, from, to, steps); }


        internal static List<Pos> DevLastWalk { get; private set; }


        internal static List<Pos> DevLastRun { get; private set; }


        internal static void Step(float dt)
        {
            if (!_playing || _b == null || _holder == null) return;
            FreezeTick(dt);
            _wait -= dt * Speed;
            _landClock += dt * Speed;
            if (_peekId >= 0)
            {
                _peekClock += dt * Speed;
                if (_peekBackAt >= 0f && _peekClock >= _peekBackAt + PeekBack) _peekId = -1;
            }
            for (int i = 0; i < _timed.Count; i++)
            {
                float left = _timed[i].Key - dt * Speed;
                if (left > 0f) { _timed[i] = new KeyValuePair<float, Action>(left, _timed[i].Value); continue; }
                Action act = _timed[i].Value;
                _timed.RemoveAt(i--);
                ProbeLog.Try("到点的动画", act);
            }
            int guard = 0;
            while (_playing && _wait <= 0f && guard++ < 200)
            {
                if (_queueAt >= _queue.Count)
                {
                    if (_timed.Count > 0) { FlushRebuild(); return; }



                    if (_tailWait && Floater.Live + Exclaim.Live > 0 && _tailClock < TailMax)
                    {
                        _tailClock += dt * Speed;
                        FlushRebuild();
                        return;
                    }
                    FeelPlaybackDone();
                    DevLastPlayEvents = _queue.Count;
                    FinishPlayback();
                    return;
                }
                int at = _queueAt++;
                long beatT0 = Hitch.Now();
                FollowEvent(_queue[at]);
                ShutterStep(_queue[at]);


                float feel = 0f;
                BattleEvent fe = _queue[at];
                ProbeLog.Try("动效", () => { feel = FeelBeat(fe, at); });
                float beat = _handled.Contains(at) ? HandledBeat(_queue[at]) : PlayBeat(_queue[at], at);
                _wait = GruntWait(at, LandBeat(at, Mathf.Max(beat, feel)));
                Hitch.Piece(_queue.Count > at ? _queue[at].Type.ToString() : "?", beatT0);

                if (_playing && at < _queue.Count) StatusAfterBeat(_queue[at]);
            }
            FlushRebuild();
        }


        private static float HandledBeat(BattleEvent e)
        {
            Note(e);
            UpdateLogText();
            return 0f;
        }


        private static bool IsAlert(BattleEvent e)
        {
            return e.Type == EventType.HeardNoise || e.Type == EventType.TurnedHostile || e.Type == EventType.Challenged || e.Type == EventType.Witnessed
                || e.Type == EventType.AlarmCutSeen;
        }







        private static float AlertGroup(int from)
        {
            var who = new List<int>();
            int end = from;
            for (int i = from; i < _queue.Count; i++)
            {
                BattleEvent e = _queue[i];
                bool alert = IsAlert(e);
                if (!alert && e.Type != EventType.Noise && Animated(e.Type)) break;
                end = i;
                if (alert && _visFacing.Remove(e.UnitId)) RebuildSoon();
                if (alert && !_exclaimed.Contains(e.UnitId) && !who.Contains(e.UnitId)) who.Add(e.UnitId);
            }
            if (who.Count == 0) return -1f;
            for (int i = from + 1; i <= end; i++)
            {
                _handled.Add(i);
                BattleEvent e = _queue[i];
                if (e.Type == EventType.Noise) Ring(e, i);
            }
            foreach (int id in who) _exclaimed.Add(id);
            After(AlertPause, () =>
            {
                if (_fxLayer == null || _b == null) return;
                foreach (int id in who) ExclaimAt(PosOf(id));
            });
            return AlertPause + 0.30f;
        }


        private static bool Ring(BattleEvent e, int index)
        {
            if (_ringEarly.Contains(index)) return false;
            Battle b = _b;
            Pos src = e.From;
            int radius = e.Amount;
            SoundRing.Spawn(_fxLayer, src, radius, e.TargetId, b.Grid, c => b.Hears(src, radius, c), _ox, _oy, _cell);
            return true;
        }







        private static void RingWithShot(int index)
        {
            for (int i = index + 1; i < _queue.Count; i++)
            {
                BattleEvent n = _queue[i];
                if (n.Type == EventType.Noise && n.TargetId == NoiseKind.Gunshot)
                {
                    if (Ring(n, i)) _ringEarly.Add(i);
                    return;
                }
                bool nextShot = (n.Type == EventType.ShotHit || n.Type == EventType.ShotMiss || n.Type == EventType.EnemyShotHit || n.Type == EventType.EnemyShotMiss) && n.Amount == 0;
                if (nextShot || n.Type == EventType.Moved || n.Type == EventType.RoundStart) return;
            }
        }







        private static void ExclaimAt(Pos c)
        {
            float px = _ox + c.X * _cell, py = _oy + c.Y * _cell;

            float pip = Mathf.Max(5f, _cell * 0.11f), by = py + _cell * 0.88f - _cell * 1.02f, top = by - pip - 5f;
            float size = Mathf.Round(_cell * 0.30f), iy = Mathf.Round(top - size - 3f);
            float unit = size / 11f;
            float w = Mathf.Round(unit * 7f), h = Mathf.Round(unit * 13f);
            float x = Mathf.Round(px + (_cell - w) / 2f), y = Mathf.Round(iy - 3f - h);
            if (y < VTop + 2f) { x = Mathf.Round(px + _cell * 0.80f); y = Mathf.Round(by); }
            Exclaim.Spawn(_fxLayer, x, y, w, h, Art.Get("nr_icon_exclaim"), _cell);
        }


        private static float PlayBeat(BattleEvent e, int index)
        {
            Note(e);
            ClearBeat();
            ItemFloat(e);
            float time = 0f;
            int pid = _b.Player.Id;

            bool ringThenAlert = e.Type == EventType.Noise && index + 1 < _queue.Count && IsAlert(_queue[index + 1]);
            if (IsAlert(e) || ringThenAlert)
            {
                if (ringThenAlert) Ring(e, index);
                float pause = AlertGroup(ringThenAlert ? index + 1 : index);
                if (ringThenAlert && pause >= 0f) _handled.Add(index + 1);
                if (pause >= 0f || ringThenAlert)
                {
                    BeatAnims(); RebuildSoon();
                    DrawSide(_b.Player);
                    UpdateLogText();
                    return pause >= 0f ? pause : 0.12f;
                }
                if (e.Type != EventType.HeardNoise) { UpdateLogText(); return 0f; }
            }
            switch (e.Type)
            {
                case EventType.Moved:
                    {
                        int cells = Math.Max(1, e.Amount);
                        _visPos[e.UnitId] = e.To;
                        _beatMoveId = e.UnitId; _beatMoveFrom = e.From; _beatMoveCells = cells;
                        _beatMovePath = WalkPath(e.UnitId, e.From, e.To, e.Amount);
                        time = Mathf.Min(0.60f, 0.13f * cells) + 0.08f;
                        break;
                    }
                case EventType.MeleeHit: case EventType.MeleeMiss:
                    _beatLungeId = pid; _beatLungeAt = PosOf(e.TargetId);
                    SwingSound(PlayerMeleeClass());
                    if (e.Type == EventType.MeleeMiss) Floater.Spawn(_fxLayer, Chest(PosOf(e.TargetId)), Loc.T("nightrun.battle.float_miss"), Ui.Dim, _cell);
                    time = 0.26f;
                    break;
                case EventType.ZapHit: case EventType.ZapMiss:

                    if (e.Type == EventType.ZapMiss) Floater.Spawn(_fxLayer, Chest(PosOf(e.TargetId)), Loc.T("nightrun.battle.float_miss"), Ui.Dim, _cell);
                    time = 0.26f;
                    break;
                case EventType.EnemyHit: case EventType.EnemyMiss:
                    _beatLungeId = e.UnitId; _beatLungeAt = PosOf(e.TargetId);
                    {
                        Unit att = _b.Units.Find(x => x.Id == e.UnitId);
                        if (att != null && !att.Pest) SwingSound(att.AttackClass);
                    }
                    if (e.Type == EventType.EnemyMiss) Floater.Spawn(_fxLayer, Chest(PosOf(e.TargetId)), Loc.T("nightrun.battle.float_miss"), Ui.Dim, _cell);
                    time = 0.26f;
                    break;
                case EventType.ShotHit: case EventType.ShotMiss:
                    {
                        if (FromBand(index))
                        {
                            if (e.Type == EventType.ShotMiss) LandFloat(e.TargetId, MissWord(e), Ui.Dim);
                            time = 0.03f;
                            break;
                        }
                        if (_burstEarly.Contains(index))
                        {


                            if (e.Type == EventType.ShotMiss && !FallenNow(e.TargetId)) LandFloat(e.TargetId, MissWord(e), Ui.Dim);
                            time = (index >= _landEnd ? BurstTailBeat : 0f) + EndPeekIfLast(pid, index, 0.03f);
                            break;
                        }
                        if (_volleyEarly.Contains(index))
                        {


                            if (e.Type == EventType.ShotMiss && _landAt.ContainsKey(index)) LandFloat(e.TargetId, Loc.T("nightrun.battle.float_miss"), Ui.Dim);
                            time = (_landAt.ContainsKey(index) && index >= _landEnd && e.Type == EventType.ShotMiss ? BurstTailBeat : 0f) + EndPeekIfLast(pid, index, 0.03f);
                            break;
                        }

                        Pos aimAt = PosOf(e.TargetId);
                        Vector2 a = ShotStart(PosOf(pid), e.From), hitAt = Chest(aimAt);
                        a = DualMuzzle(a);
                        Vector2 b = e.Type == EventType.ShotMiss ? MissEnd(index, e, a, aimAt) : HitEnd(e, a, hitAt);

                        float lead = e.Amount == 0 ? StartPeek(pid, PosOf(pid), e.From) : 0f;
                        float fly = Tracer.FlyTime(a, b, _cell);
                        WeaponSpec gun = ShotGun();


                        float burst = e.Amount == 0 ? FireBurst(index, gun, lead) : -1f;

                        Fire(index, e.Amount == 0, gun, a, b, hitAt, e.Type == EventType.ShotMiss && !FallenNow(e.TargetId) ? aimAt : (Pos?)null, lead);
                        if (burst >= 0f) _landAt[index] = lead + LandTime(index, a, b, hitAt, e.Type == EventType.ShotMiss);

                        else if (e.Amount == 0) fly = Mathf.Max(fly, FireVolley(index, gun, a, lead));
                        time = lead + fly + 0.03f + EndPeekIfLast(pid, index, lead + fly + 0.03f);
                        break;
                    }
                case EventType.ShotgunBlast:
                    time = PlayBlast(e, index);
                    break;
                case EventType.GrenadeBlast:
                    time = PlayGrenade(e, index);
                    break;
                case EventType.BandShot:
                    time = PlayBandShot(e, index);
                    break;
                case EventType.EnemyShotHit: case EventType.EnemyShotMiss:
                    {


                        Pos aimAt = PosOf(e.TargetId);
                        if (_burstEarly.Contains(index))
                        {

                            if (e.Type == EventType.EnemyShotMiss) LandFloat(e.TargetId, MissWord(e), Ui.Dim);
                            time = (index >= _landEnd ? BurstTailBeat : 0f) + EndPeekIfLast(e.UnitId, index, 0.03f);
                            break;
                        }
                        if (_volleyEarly.Contains(index))
                        {

                            if (e.Type == EventType.EnemyShotMiss && _landAt.ContainsKey(index)) LandFloat(e.TargetId, Loc.T("nightrun.battle.float_miss"), Ui.Dim);
                            time = (_landAt.ContainsKey(index) && index >= _landEnd && e.Type == EventType.EnemyShotMiss ? BurstTailBeat : 0f) + EndPeekIfLast(e.UnitId, index, 0.03f);
                            break;
                        }
                        Vector2 a = ShotStart(PosOf(e.UnitId), e.From), hitAt = e.Type == EventType.EnemyShotHit ? Chest(e.To) : Chest(aimAt);
                        Vector2 b = e.Type == EventType.EnemyShotMiss ? MissEnd(index, e, a, aimAt) : HitEnd(e, a, hitAt);
                        Unit shooter = _b.Find(e.UnitId);
                        float lead = e.Amount == 0 ? StartPeek(e.UnitId, PosOf(e.UnitId), e.From) : 0f;
                        float fly = Tracer.FlyTime(a, b, _cell);
                        WeaponSpec egun = shooter != null && shooter.Gun != null ? shooter.Gun.Weapon : null;
                        float eburst = e.Amount == 0 ? FireBurst(index, egun, lead) : -1f;
                        Fire(index, e.Amount == 0, egun, a, b, hitAt, e.Type == EventType.EnemyShotMiss ? aimAt : (Pos?)null, lead);

                        if (eburst >= 0f) _landAt[index] = lead + LandTime(index, a, b, hitAt, e.Type == EventType.EnemyShotMiss);

                        float span = lead + fly + (e.Amount == 0 ? 0.10f : 0.03f);
                        time = span + EndPeekIfLast(e.UnitId, index, lead + fly + 0.03f);
                        break;
                    }
                case EventType.EnemyShotVoid:
                    Floater.Spawn(_fxLayer, Chest(PosOf(e.UnitId)), Loc.T("nightrun.battle.float_no_sight"), Ui.Dim, _cell);
                    time = 0.30f;
                    break;
                case EventType.Shouted:
                    Floater.Spawn(_fxLayer, Chest(PosOf(e.UnitId)), Loc.T("nightrun.battle.float_shout"), Ui.Warn, _cell);
                    time = 0.30f;
                    break;
                case EventType.Warned:
                    Floater.Spawn(_fxLayer, Chest(PosOf(e.UnitId)), Loc.T("nightrun.battle.float_warn"), Ui.Warn, _cell);
                    time = 0.30f;
                    break;
                case EventType.Noise:


                    time = Ring(e, index) ? 0.12f : 0f;
                    break;
                case EventType.HeardNoise:

                    time = 0f;
                    break;
                case EventType.EnemyJammed:

                    Floater.Spawn(_fxLayer, Chest(PosOf(e.UnitId)), Loc.T("nightrun.battle.float_jam"), Ui.Warn, _cell);
                    JamSound();
                    time = 0.40f;
                    break;
                case EventType.Jammed:
                    Floater.Spawn(_fxLayer, Chest(PosOf(pid)), Loc.T("nightrun.battle.float_jam"), Ui.Warn, _cell);
                    JamSound();
                    time = 0.40f;
                    break;
                case EventType.EnemyMisfire:
                case EventType.Misfire:

                    Floater.Spawn(_fxLayer, Chest(PosOf(e.Type == EventType.Misfire ? pid : e.UnitId)), Loc.T("nightrun.battle.float_misfire"), Ui.Warn, _cell);
                    JamSound();
                    time = 0.40f;
                    break;
                case EventType.EnemyJamCleared:
                    Floater.Spawn(_fxLayer, Chest(PosOf(e.UnitId)), Loc.T("nightrun.battle.clear_jam"), Ui.Dim, _cell);
                    time = 0.26f;
                    break;
                case EventType.EnemyReloaded:
                    Floater.Spawn(_fxLayer, Chest(PosOf(e.UnitId)), Loc.T("nightrun.battle.btn_reload"), Ui.Dim, _cell);
                    time = 0.26f;
                    break;
                case EventType.Shielded:


                    {
                        Pos sp = PosOf(e.TargetId);
                        int sd = PosOf(_b.Player.Id).X > sp.X ? 1 : -1;
                        if (sp.X + sd < 0 || sp.X + sd >= _b.Grid.W) sd = -sd;
                        _shieldSide[e.TargetId] = sd;
                    }
                    time = 0f;
                    break;
                case EventType.Damaged:

                    if (BulletLanded(index, e.UnitId) || MeleeLanded(index, e.UnitId)) HitSound(e.Amount <= 0);
                    if (e.Amount > 0)
                    {
                        _visHp[e.UnitId] = Math.Max(0, Hp(e.UnitId) - e.Amount);
                        _beatShakeId = e.UnitId;

                        bool sneak = _sneakHits.Contains(index);
                        if (_beatCritId == e.UnitId) LandFloat(e.UnitId, SneakWord(sneak, Loc.T("nightrun.battle.float_crit", e.Amount)), Ui.Bad, 1.25f);
                        else LandFloat(e.UnitId, SneakWord(sneak, "-" + e.Amount), Ui.Bad);
                        _shieldSide.Remove(e.UnitId);

                        time = 0.28f;
                    }
                    else if (index > 0 && ArmorNote(_queue[index - 1].Type) && _queue[index - 1].UnitId == e.UnitId)
                    {
                        time = 0.04f;
                    }
                    else
                    {
                        LandFloat(e.UnitId, SneakWord(_sneakHits.Contains(index), Loc.T("nightrun.battle.float_unhurt")), Ui.Dim);
                        time = 0.20f;
                    }
                    _shieldSide.Remove(e.UnitId);
                    break;
                case EventType.ArmorHit:

                    _visAr[e.UnitId] = Math.Max(0, Ar(e.UnitId) - e.Amount);

                    LandFloat(e.UnitId, SneakWord(_sneakHits.Contains(index + 1) && _queue[index + 1].Amount <= 0, Loc.T("nightrun.battle.float_armor_hit", e.Amount)), Ui.Cyan);
                    time = 0.24f;
                    break;
                case EventType.LinerSoak:

                    _visAr[e.UnitId] = Math.Max(0, Ar(e.UnitId) - e.Amount);
                    LandFloat(e.UnitId, Loc.T("nightrun.battle.float_armor_hit", e.Amount), Ui.Cyan);
                    time = 0.24f;
                    break;
                case EventType.Poured:

                    Floater.Spawn(_fxLayer, Chest(PosOf(e.TargetId)), Loc.T("nightrun.battle.float_pour", e.Amount), Ui.Warn, _cell);
                    time = 0.3f;
                    break;
                case EventType.Dressed:
                    _visTemp[e.UnitId] = Temp(e.UnitId) + e.Amount;
                    break;
                case EventType.TempSoak:

                    _visTemp[e.UnitId] = Math.Max(0, Temp(e.UnitId) - e.Amount);
                    bool sneakHere = index + 1 < _queue.Count && _sneakHits.Contains(index + 1) && _queue[index + 1].Amount <= 0;
                    LandFloat(e.UnitId, SneakWord(sneakHere, Loc.T("nightrun.battle.float_temp_hit", e.Amount)), Ui.Ink);
                    time = 0.24f;
                    break;
                case EventType.Aimed:
                    Floater.Spawn(_fxLayer, Chest(PosOf(pid)), Loc.T("nightrun.battle.float_aimed"), Ui.Warn, _cell);
                    time = 0.18f;
                    break;
                case EventType.AimLost:
                    Floater.Spawn(_fxLayer, Chest(PosOf(pid)), Loc.T("nightrun.battle.float_aim_lost"), Ui.Dim, _cell);
                    time = 0.22f;
                    break;
                case EventType.BleedStart:
                    Floater.Spawn(_fxLayer, Chest(PosOf(e.UnitId)), Loc.T("nightrun.battle.float_bleed"), Ui.Bad, _cell);
                    time = 0.18f;
                    break;
                case EventType.BleedTick:
                    _visHp[e.UnitId] = Math.Max(0, Hp(e.UnitId) - e.Amount);
                    Floater.Spawn(_fxLayer, Chest(PosOf(e.UnitId)), "-" + e.Amount, Ui.Bad, _cell);
                    time = 0.18f;
                    break;

                case EventType.UnitDown:
                    if (Topple(e.UnitId)) time = 0.24f;
                    else { _visStanding.Remove(e.UnitId); time = 0.16f; }
                    break;
                case EventType.PlayerDown:
                    if (!Topple(pid)) _visStanding.Remove(pid);
                    time = 0.30f;
                    break;
                case EventType.Surrendered:
                case EventType.Fled:
                    {

                        Floater.Spawn(_fxLayer, Chest(PosOf(e.UnitId)), Loc.T(e.Type == EventType.Surrendered ? "nightrun.battle.float_surrendered" : "nightrun.battle.float_fled"), Ui.Warn, _cell);
                        DevGoneFloats++;
                        time = GoneHold;
                    }
                    break;
                case EventType.Emerged:
                    _visHidden.Remove(e.UnitId);
                    time = 0.22f;
                    break;

                case EventType.AlarmRun:

                    Floater.Spawn(_fxLayer, Chest(PosOf(e.UnitId)) - new Vector2(0f, _cell * 0.8f), Loc.T("nightrun.battle.float_alarm_run"), Ui.Bad, _cell);
                    time = 0.45f;
                    break;
                case EventType.AlarmRung:
                    _visAlarmPending = false;
                    Floater.Spawn(_fxLayer, Chest(e.To), Loc.T("nightrun.battle.float_alarm"), Ui.Bad, _cell);
                    time = 0.60f;
                    break;
                case EventType.Reinforced:
                case EventType.LedgerSpawned:
                    _visHidden.Remove(e.UnitId);
                    Floater.Spawn(_fxLayer, Chest(e.To), Loc.T("nightrun.battle.float_reinforce"), Ui.Bad, _cell);
                    time = 0.30f;
                    break;
                case EventType.Returned:
                    _visHidden.Remove(e.UnitId);
                    Floater.Spawn(_fxLayer, Chest(e.To), Loc.T("nightrun.battle.float_returned"), Ui.Warn, _cell);
                    time = 0.30f;
                    break;
                case EventType.AlarmCut:
                    Floater.Spawn(_fxLayer, Chest(e.To), Loc.T("nightrun.battle.float_cut"), Ui.Dim, _cell);
                    time = 0.30f;
                    break;

                case EventType.Gnawed:
                    _beatGnawId = e.UnitId;
                    DevGnawPlayed++;
                    time = Motion.GnawTime + 0.04f;
                    break;

                case EventType.HardCardFx:
                    {
                        string t = HardCardFloat(e);
                        if (!string.IsNullOrEmpty(t)) Floater.Spawn(_fxLayer, Chest(e.To), t, Ui.Bad, _cell);
                        time = 0.30f;
                    }
                    break;

                case EventType.Stole:

                    _beatLungeId = e.UnitId; _beatLungeAt = PosOf(e.TargetId);
                    Floater.Spawn(_fxLayer, Chest(PosOf(e.TargetId)), Loc.T("nightrun.card.float_stolen", ItemKinds.Name((ItemKind)e.Amount)), Ui.Bad, _cell);
                    Toast.Bad(Loc.T("nightrun.card.toast_stolen", Name(e.UnitId), ItemKinds.Name((ItemKind)e.Amount)));
                    time = 0.40f;
                    break;
                case EventType.Escaped:
                case EventType.CarrierLeft:
                    {

                        int gone = e.UnitId;
                        Floater.Spawn(_fxLayer, Chest(PosOf(gone)), Loc.T("nightrun.card.float_escaped"), Ui.Warn, _cell);
                        After(GoneHold, () => _visStanding.Remove(gone));
                        FadeLeaving(gone);
                        time = GoneHold;
                    }
                    break;
                case EventType.Pushed:

                    if (e.Amount == 0)
                    {
                        _visPos[e.TargetId] = e.To;
                        _beatMoveId = e.TargetId; _beatMoveFrom = e.From; _beatMoveCells = 1;
                        _beatMovePath = new List<Pos> { e.From, e.To };
                        time = 0.30f;
                    }
                    else
                    {
                        _beatShakeId = e.TargetId;
                        Floater.Spawn(_fxLayer, Chest(e.From), Loc.T("nightrun.skill.float_crash"), Ui.Warn, _cell);
                        time = 0.30f;
                    }
                    break;
                case EventType.KickedBack: time = KickBeat(e); break;
                case EventType.Hobbled:
                    Floater.Spawn(_fxLayer, Chest(PosOf(e.TargetId)), Loc.T("nightrun.card.float_hobbled"), Ui.Bad, _cell);
                    time = 0.25f;
                    break;
                case EventType.WindUpBroken:
                    Floater.Spawn(_fxLayer, Chest(PosOf(e.UnitId)) - new Vector2(0f, _cell * 0.8f), Loc.T(e.TargetId == 1 ? "nightrun.card.float_windup_void" : "nightrun.card.float_windup_broken"), Ui.Dim, _cell);
                    time = 0.35f;
                    break;
                case EventType.Junk:

                    _beatLungeId = e.UnitId; _beatLungeAt = e.To;
                    if (e.Amount == 0) Floater.Spawn(_fxLayer, Center(e.To), Loc.T("nightrun.battle.float_miss"), Ui.Dim, _cell);
                    time = 0.35f;
                    break;
                case EventType.Rallied:
                    Floater.Spawn(_fxLayer, Chest(PosOf(e.UnitId)) - new Vector2(0f, _cell * 0.8f), Loc.T("nightrun.card.float_rallied"), Ui.Bad, _cell);
                    time = 0.35f;
                    break;

                case EventType.Reacted: case EventType.Countered: case EventType.TrapSprung: case EventType.EnemyThrown:
                case EventType.DualShot: case EventType.DualStrike: case EventType.CqbStep: case EventType.Pried: case EventType.Crashed:
                case EventType.Knocked:
                case EventType.HandShot: case EventType.HandThorn:
                    time = SkillBeat(e);
                    break;
                case EventType.ShutterRaised: case EventType.ShutterLowered:

                    ShutterSound(e.Type == EventType.ShutterRaised);
                    time = 0.25f;
                    break;
                case EventType.ShuttersFlipped:
                case EventType.DoorOrdered:
                    ShutterSound(true);
                    time = 0.45f;
                    break;
                default:
                    UpdateLogText();
                    return 0f;
            }
            BeatAnims(); RebuildSoon();
            DrawSide(_b.Player);
            UpdateLogText();
            return time;
        }


        private static void FinishPlayback()
        {
            if (!NRD.DirectorHost.Native)
            {
                FinishPlaybackBase();
                return;
            }
            Battle hiveCameraFinishState = default;
            try
            {
                NRD.HiveCameraFinish.Before(_b, _queue, out hiveCameraFinishState);
                FinishPlaybackBase();
            }
            finally
            {
                NRD.HiveCameraFinish.Restore(hiveCameraFinishState);
            }
        }

        private static void FinishPlaybackBase()
        {
            if (!_playing) return;
            for (; _queueAt < _queue.Count; _queueAt++) Note(_queue[_queueAt]);
            bool enemyTurn = _tailWait && !FastNow;
            StopPlayback();


            if (_fast)
            {
                _fast = false;
                ProbeLog.Line("[战斗] 快进关（这一段放完）");
                if (_btnEnd != null) SetBtn(_btnEnd, Loc.T("nightrun.battle.btn_end"), true, false);
            }
            if (_b == null || _holder == null) return;
            if (!_b.IsOver) EnsureVisible(_b.Player.Pos);
            _finishing = true;
            try { Refresh(true); }
            finally { _finishing = false; }
            if (enemyTurn && !_b.IsOver)
            {
                StartIntro();
                if (!_introOn) Banner(true);
            }
            if (!_b.IsOver) ProbeLog.Try("记敌情", LogEnemies);
            ReportEnd();
        }

        private static void StopPlayback()
        {
            _playing = false;
            _queue.Clear();
            _queueAt = 0;
            _timed.Clear();
            _handled.Clear();
            _ringEarly.Clear();
            _volleyEarly.Clear();
            _burstEarly.Clear();
            _landAt.Clear(); _landEnd = -1;
            _gruntRush.Clear();
            _visPos.Clear(); _visHp.Clear(); _visAr.Clear(); _visTemp.Clear(); _visHidden.Clear(); _visStanding.Clear();
            _visFacing.Clear(); _sneakHits.Clear();
            _visShutter.Clear();
            _peekId = -1;
            ClearBeat();
            FeelStop();
        }


        private static void After(float delay, Action act) { _timed.Add(new KeyValuePair<float, Action>(delay, act)); }





        private static void UpdateLogText()
        {
            if (_logText == null) return;
            _logText.text = SideCol.FitLog(_logText, _log, true);
        }
    }
}
