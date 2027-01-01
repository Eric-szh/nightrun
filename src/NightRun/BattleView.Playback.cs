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







        private static void StartPlayback()
        {
            Battle _b = PlayScreen.Truth;
            if (BeforePlay != null) ProbeLog.Try("扣掉作者的函数用掉的物品", BeforePlay);
            _queue.Clear();
            HpAimClear();
            FeelPlaybackStart();

            _order = new ShownOrder(_b, _eventsShown, DevGruntSerial);
            DropFinale(false);
            foreach (int ev in _order.Queue) _queue.Add(_b.Events[ev]);
            _eventsShown = _b.Events.Count;
            bool any = _queue.Exists(e => ShownOrder.Animated(e.Type));
            PlayScreen.Queue(_order);
            GruntBatch();
            if (!any || _fxLayer == null)
            {


                PlayScreen.End();
                bool turn = false;
                int done = 0;
                foreach (BattleEvent e in _queue)
                {
                    Note(e, After(done));
                    WriteHeld(++done);
                    if (_fxLayer == null) continue;

                    BattleEvent fe = e;
                    ProbeLog.Try("动效", () => FeelBeat(fe, -1));
                    FigureBeat(e);
                    if (e.Type == EventType.RoundStart) turn = true;
                    if (e.Type == EventType.Aimed || e.Type == EventType.AimLost || e.Type == EventType.BleedStart) FxSay(HitWord.Say(e).Value);
                    else ItemFloat(e);
                }
                WriteHeld(int.MaxValue);
                _queue.Clear();
                PlayedOut();
                if (turn && !_b.IsOver && !_b.FoesThinking() && !_thought) Banner(true);
                return;
            }
            if (_queue.Exists(e => e.Type == EventType.RoundStart) && !_queue.Exists(e => e.Type == EventType.AlliesActed)) Banner(false);

            _reactGunHand = -1;
            _dualHand = -1;
            MarkSneakHits();
#if !NR_RELEASE
            DevNoteStart();
#endif
            _playing = true;
            _queueAt = 0;
            _wait = 0f;
            _landAt.Clear(); _landEnd = -1;
            _tailWait =_queue.Exists(e => e.Type == EventType.RoundStart);
            _tailClock = 0f;
            if (!_thought) ClearEdges();
            ClearBeat();
            Clear(_aimLayer);
            Clear(_boxLayer);
            _redrawDue = _restDue = _sceneDue = false;
            _tintsDue = _justAsked = true;
            DropPickedLook();
            StrikeBegin();
            _begunAt = Time.frameCount;
        }





        private static void DropPickedLook()
        {
            if (_sayRoot != null) { HideBtnTip(); ShowSay(_hint); }
            _kickAdd[0] = _kickAdd[1] = 0;
            _recoilAim[0] = _recoilAim[1] = false;
            Raise(_btnFire);
            Raise(_btnMove);
            Raise(_btnCharge);
            Raise(_btnEnd);
            foreach (KeyValuePair<SkillRow, UiButton> kv in _skillBtns) Raise(kv.Value);
        }

        private static void Raise(UiButton b)
        {
            if (b == null || !b.Primary) return;
            b.Primary = false;
            b.Apply();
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


        internal static Dir DevShownFacing(Unit u)
        {
            return ShownFacing(_b.Find(u.Id) ?? u);
        }


        internal static readonly Dictionary<int, int> DevPlayStartHp = new Dictionary<int, int>();

#if !NR_RELEASE
        private static void DevNoteStart()
        {
            DevPlayStartHp.Clear();
            using (PlayScreen.Before()) foreach (Unit u in _b.Units) DevPlayStartHp[u.Id] = u.Hp;
        }
#endif


        private static void ItemFloat(BattleEvent e)
        {
            if (_fxLayer == null || _b == null) return;
            switch (e.Type)
            {
                case EventType.ItemUsed: FxSay(PosOf(e.UnitId), ItemKinds.Name((ItemKind)e.Amount), Ui.Good); break;
                case EventType.UnitDown:
                case EventType.PlayerDown: MarkDown(e.UnitId); break;
                case EventType.Cleared: ClearedBanner(); break;
                case EventType.Dosed: FxSay(PosOf(e.UnitId), DoseName(e.Amount), Ui.Good); break;
                case EventType.Thrown: if (!FeelOn) FxSayFloor(e.To, HitWord.Thrown((ItemKind)e.Amount)); break;
                case EventType.GrenadeDodged: FxDodge(e.UnitId, FxBody(e.From)); break;
                case EventType.Flashed: FxSay(PosOf(e.UnitId), Loc.T("nightrun.battle.float_flashed"), Ui.Warn); break;
                case EventType.SmokeGone: FxSayFloor(e.From, Loc.T("nightrun.battle.float_smoke_gone"), Ui.Dim); break;
                case EventType.ArmorMended: FxSay(PosOf(e.UnitId), Loc.T("nightrun.battle.float_armor_mend", e.Amount), Ui.Cyan); break;
                default: SkillFloat(e); break;
            }
        }


        private static bool Upright(Unit u)
        {
            return !u.Down || u.Captive;
        }

        private static void ClearBeat() { _beatMoveId = _beatLungeId = _beatShakeId = _beatGnawId = -1; _beatKnock = Vector2.zero; _beatMoveCells = 0; _beatMovePath = null; _beatWalks = false; }







        private static List<Pos> WalkPath(int moverId, Pos from, Pos to, int steps)
        {
            if (_b == null || steps <= 0 || from == to) return null;
            Grid g = _b.Grid;
            if (!g.InBounds(from) || !g.InBounds(to)) return null;
            if (steps == 1) return g.Distance(from, to) == 1 ? new List<Pos> { from, to } : null;
            List<Pos> drawn = DrawnWalk(moverId, from, to, steps);
            if (drawn != null) return drawn;
            Func<Pos, bool> blocked = q =>
            {
                if (q == to) return false;
                if (ShownClosedAt(q) || _b.AlarmBlocks(q)) return true;
                foreach (Unit o in _b.Units)
                {
                    if (o.Id == moverId || !Upright(o)) continue;
                    if (PosOf(o.Id) == q) return true;
                }
                return false;
            };
            var tries = new List<Func<Pos, bool>>();
            Unit mover = _b.Find(moverId);
            HashSet<Pos> harms = HarmsOf(moverId);
            if (mover != null && mover.IsAlly && !AllySight.Ignored(_b, mover))
            {

                var watched = new HashSet<Pos>();
                foreach (Unit u in _b.Units)
                    if (!u.IsAlly && !u.Down && u.Mood == Mood.Unaware)
                        foreach (Pos c in _b.VisionOf(u, mover)) watched.Add(c);
                if (watched.Count > 0) tries.Add(q => blocked(q) || (watched.Contains(q) && q != to));
            }
            tries.Add(blocked);
            Func<Func<Pos, bool>, Func<Pos, bool>> avoiding = bl => q => bl(q) || q != to && harms.Contains(q);
            if (harms != null) tries.InsertRange(0, tries.ConvertAll<Func<Pos, bool>>(bl => avoiding(bl)));
            int ti = g.Index(to);
            foreach (Func<Pos, bool> bl in tries)
            {
                int[] parent = new int[g.Count];
                int[] dist = g.Flood(from, bl, steps, parent);
                if (dist[ti] == steps) return WithStart(from, g.WayBack(parent, from, to));
            }

            foreach (Func<Pos, bool> bl in harms == null ? new[] { blocked } : new[] { avoiding(blocked), blocked })
            {
                int[] back = g.Flood(to, bl, steps, null);
                if (back[g.Index(from)] < 0) continue;
                var walk = new List<Pos> { from };
                var seen = new HashSet<Pos> { from };
                if (Dfs(g, bl, back, to, steps, walk, seen)) return walk;
            }

            var open = new int[g.Count];
            int[] far = g.Flood(from, q => q != to && (ShownClosedAt(q) || _b.AlarmBlocks(q)), g.Count, open);
            if (far[ti] < 0) { DevWalkStraight++; return null; }
            return WithStart(from, g.WayBack(open, from, to));
        }


        private static HashSet<Pos> HarmsOf(int moverId)
        {
            Unit u = _b.Find(moverId);
            return u != null ? _b.HarmsKnownTo(u) : null;
        }


        private static List<Pos> WithStart(Pos from, List<Pos> way) { way.Insert(0, from); return way; }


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
            HashSet<Pos> harms = HarmsOf(moverId);
            if (harms != null) harms.ExceptWith(path);
            var outp = new List<Pos> { path[0] };
            int a = 0;
            while (a < path.Count - 1)
            {
                int b = path.Count - 1;
                while (b > a + 1 && !ClearRun(moverId, path[a], path[b], dest, harms)) b--;
                outp.Add(path[b]);
                a = b;
            }
            return outp;
        }

        private static bool ClearRun(int moverId, Pos p, Pos q, Pos dest, HashSet<Pos> harms)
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
                        if (!g.InBounds(c) || !g.Walkable(c) || ShownClosedAt(c) || _b.AlarmBlocks(c) || harms != null && harms.Contains(c)) return false;
                        if (c == p || c == dest) continue;
                        foreach (Unit o in _b.Units)
                        {
                            if (o.Id == moverId || !Upright(o)) continue;
                            if (PosOf(o.Id) == c) return false;
                        }
                    }
            }
            return true;
        }


        internal static List<Pos> DevLastWalk { get; private set; }


        internal static List<Pos> DevLastRun { get; private set; }

        private static int _begunAt;

        internal static bool JustBegun { get { return _begunAt == Time.frameCount; } }


        internal static void Step(float dt)
        {
            if (!_playing || _b == null || _holder == null || StrikeHolds()) return;
            FreezeTick(dt);
            _wait -= dt * Speed;
            _landClock += dt * Speed;
            if (_peekId >= 0)
            {
                _peekClock += dt * Speed;
                if (_peekBackAt >= 0f && _peekClock >= _peekBackAt + ShotPath.PeekBack) _peekId = -1;
            }
            for (int i = 0; i < _timed.Count; i++)
            {
                float left = _timed[i].Key - dt * Speed;
                if (left > 0f) { _timed[i] = new KeyValuePair<float, Action>(left, _timed[i].Value); continue; }
                Action act = _timed[i].Value;
                _timed.RemoveAt(i--);
                ProbeLog.Try("到点的动画", act);
            }
            _stepped = true;
            _wounded = false;
            int guard = 0;
            if (_flushLate || _strike != null && _rebuildDue) { _flushLate = false; return; }
            while (_playing && _wait <= 0f && guard++ < 200)
            {
                if (StrikeOver()) return;
                if (_queueAt >= _queue.Count)
                {
                    if (_timed.Count > 0) return;



                    if (_tailWait && Floater.Live + Exclaim.Live > 0 && _tailClock < TailMax)
                    {
                        _tailClock += dt * Speed;
                        return;
                    }
                    if (HoldForFoes()) return;
                    FeelPlaybackDone();
                    DevLastPlayEvents = _queue.Count;
                    FinishPlayback();
                    return;
                }
                int at = _queueAt++;
                PlayScreen.Played(_queueAt);
                long beatT0 = Hitch.Now();
                FollowEvent(_queue[at]);


                float feel = 0f;
                BattleEvent fe = _queue[at];
                ProbeLog.Try("动效", () => { feel = FeelBeat(fe, at); });
                feel = Mathf.Max(feel, FigureBeat(fe, at));
                float beat = _handled.Contains(at) ? HandledBeat(_queue[at], at) : PlayBeat(_queue[at], at);
                _wait = GruntWait(at, LandBeat(at, Mathf.Max(beat, feel)));
                if (WriteHeld(at + 1)) UpdateLogText();
                Hitch.Piece(_queue.Count > at ? _queue[at].Type.ToString() : "?", beatT0);
            }


            if ((_strike != null || _wounded) && guard > 0) { _flushLate = true; _stepped = false; }
        }

        private static bool _flushLate, _wounded;


        private static bool FoesAct(int from)
        {
            for (int i = from + 1; i < _queue.Count && _queue[i].Type != EventType.RoundStart; i++) if (ShownOrder.Animated(_queue[i].Type)) return true;
            return false;
        }


        private static float HandledBeat(BattleEvent e, int index)
        {
            Note(e, After(index));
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
            int end = from, last = from;
            for (int i = from; i < _queue.Count; i++)
            {
                BattleEvent e = _queue[i];
                bool alert = IsAlert(e);
                if (e.Type == EventType.RoundStart || e.Type == EventType.AlliesActed) break;
                if (!alert && e.Type != EventType.Noise && ShownOrder.Animated(e.Type)) break;
                end = i;
                if (alert || e.Type == EventType.Noise) last = i;
                if (alert && !_exclaimed.Contains(e.UnitId) && !who.Contains(e.UnitId)) who.Add(e.UnitId);
            }
            if (who.Count == 0) return -1f;
            for (int i = from + 1; i <= end; i++)
            {
                _handled.Add(i);
                BattleEvent e = _queue[i];
                if (e.Type == EventType.Noise) Ring(e, i);
            }
            PlayScreen.Played(last + 1);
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
            if (y < MapShown().yMin + 2f) { x = Mathf.Round(px + _cell * 0.80f); y = Mathf.Round(by); }
            Exclaim.Spawn(_fxLayer, x, y, w, h, Art.Get("nr_icon_exclaim"), _cell);
        }


        private static float PlayBeat(BattleEvent e, int index)
        {
            Note(e, After(index));
            ClearBeat();
            ItemFloat(e);

            bool ringThenAlert = e.Type == EventType.Noise && index + 1 < _queue.Count && IsAlert(_queue[index + 1]);
            if (IsAlert(e) || ringThenAlert)
            {
                if (ringThenAlert) Ring(e, index);
                float pause = AlertGroup(ringThenAlert ? index + 1 : index);
                if (ringThenAlert && pause >= 0f) _handled.Add(index + 1);
                if (pause >= 0f || ringThenAlert)
                {
                    BeatAnims(); RebuildSoon();
                    MeBarSet(_b.Hero);
                    UpdateLogText();
                    return pause >= 0f ? pause : 0.12f;
                }
                if (e.Type != EventType.HeardNoise) { UpdateLogText(); return 0f; }
            }
            Func<BattleEvent, int, float> beat;
            float time = Beats.TryGetValue(e.Type, out beat) ? beat(e, index) : NoBeat;
            if (time == NoBeat) { UpdateLogText(); return 0f; }
            BeatAnims(); RebuildSoon();
            MeBarSet(_b.Hero);
            UpdateLogText();
            return time;
        }


        private static float AlliesActedBeat(BattleEvent e, int index)
        {
            if (FoesAct(index)) Banner(false);
            return 0f;
        }

        private static float WalkBeat(BattleEvent e, int index)
        {
            int cells = Math.Max(1, e.Amount);
            _beatMoveId = e.UnitId; _beatMoveFrom = e.From; _beatMoveCells = cells; _beatWalks = true;
            _beatMovePath = WalkPath(e.UnitId, e.From, e.To, e.Amount);
            return RunBeat(index, Pace.WalkAndRest(_b.Find(e.UnitId), cells));
        }

        private static float MeleeBeat(BattleEvent e, int index)
        {
            int pid = e.UnitId;
            bool shock = Shocking(pid) && e.Type == EventType.MeleeHit;
            Strikes(e, e.Hand, shock ? ShockOn + ShotArt.ShockTime - StabContact : 0f);
            bool quick = Swung(pid, e.TargetId, Misses(e), e.Hand, _b.Find(pid), StrikerClass(pid, e.Hand), e.Light);
            if (e.Type == EventType.MeleeMiss) MissedCut(e, e.Hand);
            if (!shock) return StrikeTime(e, e.Hand, quick);
            bool soaked = _queue.Find(q => q.Type == EventType.Damaged && q.UnitId == e.TargetId).Amount <= 0;
            After(ContactOf(e, e.Hand), () => HitSound(soaked, _b.Find(e.TargetId)));
            After(ShockOn, () => Electrify(pid, e.TargetId));
            After(ShockOn + 0.3f, () => { if (_b.Find(e.TargetId).StunTurns > 0) FxSay(HitWord.Stunned(e.TargetId)); });
            return ShockOn;
        }


        private static float StrikeTime(BattleEvent e, int hand, bool quick)
        {
            if (e.Type != EventType.MeleeHit && e.Type != EventType.EnemyHit) return 0.26f;
            return _strike != null ? ContactOf(e, hand) : quick && e.Type == EventType.MeleeHit ? LightContact : 0.26f;
        }


        private const float ShockOn = 0.32f;


        private static bool Shocking(int id) { Unit u; return _lastDid == ActionType.PowerShock && (u = _b.Find(id)) != null && u.IsAlly; }


        private static void Electrify(int by, int him)
        {
            RectTransform body;
            if (!_uObj.TryGetValue(him, out body) || body == null) return;
            Vector2 to = Chest(PosOf(him)), way = (Chest(PosOf(by)) - to).normalized;
            ShockFx.Begin(body, _fxLayer, FxOver(to + way * (_cell * WoundOut) - new Vector2(0f, _cell * 0.2f), PosOf(him).Y), _cell);
            Flash.Begin(body, 0.06f);
            FigureActor a = ActorOf(him);
            if (a != null) a.Play(a.Look.Motion(MotionSlots.Shocked));
            PlayMine("通电", "fx_shock");
            MarkLoud();
            if (_strike != null) _strike.Jolt();
        }


        private static float ShockLeft(int id) { ShockFx s = ShockOf(id); return s != null ? s.Left : 0f; }
        private static ShockFx ShockOf(int id) { RectTransform r; return _uObj.TryGetValue(id, out r) && r != null ? r.GetComponent<ShockFx>() : null; }


        private const float SlamSoundLag = 0.18f;

        internal const float SlamContact = 0.24f;

        internal const float LightContact = 0.12f;

        private static bool _quickHit;


        private static Pos? _slamFrom;


        private static bool Swung(int id, int target, bool miss, int hand, Unit who, WeaponClass cls, bool light)
        {
            bool slams, quick;
            if (!FigureStrikes(id, PosOf(target), miss, hand, light, out slams, out quick)) { _beatLungeId = id; _beatLungeAt = PosOf(target); }
            _slamFrom = slams ? PosOf(id) : (Pos?)null;
            _quickHit = quick;
            if (who == null || TurretSfx.Bites(who)) return quick;
            if (slams) After(SlamSoundLag, () => SwingSound(cls));
            else SwingSound(cls);
            return quick;
        }

        private static float ZapBeat(BattleEvent e, int index)
        {

            if (e.Type == EventType.ZapMiss) FxSay(HitWord.Miss(e));
            return 0.26f;
        }

        private static float EnemyMeleeBeat(BattleEvent e, int index)
        {
            Unit att = _b.Units.Find(x => x.Id == e.UnitId);
            bool quick = Swung(e.UnitId, e.TargetId, Misses(e), -1, att, att != null ? att.AttackClass : WeaponClass.Unarmed, e.Light);
            if (e.Type == EventType.EnemyMiss) MissedCut(e, -1);
            return StrikeTime(e, -1, quick);
        }

        private static float ShotBeat(BattleEvent e, int index)
        {
            int pid = e.UnitId;
            if (FromBand(index))
            {
                LandShot(e, FxBody(e.From));
                if (e.Type == EventType.ShotMiss) MissFloat(e);
                return 0.03f;
            }
            if (_burstEarly.Contains(index))
            {


                if (e.Type == EventType.ShotMiss && !FallenNow(e.TargetId)) MissFloat(e);
                return (index >= _landEnd ? BurstTailBeat : 0f) + EndPeekIfLast(pid, index, 0.03f);
            }
            if (_volleyEarly.Contains(index))
            {


                if (e.Type == EventType.ShotMiss && _landAt.ContainsKey(index)) MissFloat(e);
                return (_landAt.ContainsKey(index) && index >= _landEnd && e.Type == EventType.ShotMiss ? BurstTailBeat : 0f) + EndPeekIfLast(pid, index, 0.03f);
            }

            ShotPath way = PathOf(index, _dualHand);

            float lead = e.Amount == 0 ? StartPeek(pid, PosOf(pid), e.From) : 0f;
            float fly = way.Fly;
            WeaponSpec gun = ShooterGun(pid);


            float burst = e.Amount == 0 ? FireBurst(index, gun, lead) : -1f;

            Fire(index, e.Amount == 0, gun, way, way.Miss && !FallenNow(e.TargetId), lead);
            if (burst >= 0f) _landAt[index] = lead + way.Lands;

            else if (e.Amount == 0) fly = Mathf.Max(fly, FireVolley(index, gun, lead));
            return lead + fly + 0.03f + EndPeekIfLast(pid, index, lead + fly + 0.03f);
        }

        private static float EnemyShotBeat(BattleEvent e, int index)
        {


            if (_burstEarly.Contains(index))
            {

                if (e.Type == EventType.EnemyShotMiss) MissFloat(e);
                return (index >= _landEnd ? BurstTailBeat : 0f) + EndPeekIfLast(e.UnitId, index, 0.03f);
            }
            if (_volleyEarly.Contains(index))
            {

                if (e.Type == EventType.EnemyShotMiss && _landAt.ContainsKey(index)) MissFloat(e);
                return (_landAt.ContainsKey(index) && index >= _landEnd && e.Type == EventType.EnemyShotMiss ? BurstTailBeat : 0f) + EndPeekIfLast(e.UnitId, index, 0.03f);
            }
            ShotPath way = PathOf(index, -1);
            Unit shooter = _b.Find(e.UnitId);
            float lead = e.Amount == 0 ? StartPeek(e.UnitId, PosOf(e.UnitId), e.From) : 0f;
            float fly = way.Fly;
            WeaponSpec egun = shooter != null && shooter.Gun != null ? shooter.Gun.Weapon : null;
            float eburst = e.Amount == 0 ? FireBurst(index, egun, lead) : -1f;
            Fire(index, e.Amount == 0, egun, way, way.Miss, lead);

            if (eburst >= 0f) _landAt[index] = lead + way.Lands;

            float span = lead + fly + (e.Amount == 0 ? 0.10f : 0.03f);
            return span + EndPeekIfLast(e.UnitId, index, lead + fly + 0.03f);
        }

        private static float NoSightBeat(BattleEvent e, int index)
        {
            FxSay(PosOf(e.UnitId), Loc.T("nightrun.battle.float_no_sight"), Ui.Dim);
            return 0.30f;
        }

        private static float ShoutBeat(BattleEvent e, int index)
        {
            FxSay(PosOf(e.UnitId), Loc.T("nightrun.battle.float_shout"), Ui.Warn);
            return 0.30f;
        }


        private static float WarnBeat(BattleEvent e, int index)
        {
            FxSay(PosOf(e.UnitId), Loc.T("nightrun.battle.float_warn"), Ui.Warn);
            return 0.30f;
        }

        private static float NoiseBeat(BattleEvent e, int index)
        {


            return Ring(e, index) ? 0.12f : 0f;
        }

        private static float JamBeat(BattleEvent e, int index)
        {

            FxSay(PosOf(e.UnitId), Loc.T("nightrun.battle.float_jam"), Ui.Warn);
            JamSound();
            return 0.40f;
        }

        private static float MisfireBeat(BattleEvent e, int index)
        {

            FxSay(PosOf(e.UnitId), Loc.T("nightrun.battle.float_misfire"), Ui.Warn);
            JamSound();
            return 0.40f;
        }

        private static float JamClearedBeat(BattleEvent e, int index)
        {
            FxSay(PosOf(e.UnitId), Loc.T("nightrun.battle.clear_jam"), Ui.Dim);
            return 0.26f;
        }

        private static float EnemyReloadBeat(BattleEvent e, int index)
        {
            FxSay(PosOf(e.UnitId), Loc.T("nightrun.battle.btn_reload"), Ui.Dim);
            return 0.26f;
        }

        private static float ShieldBeat(BattleEvent e, int index)
        {


            Pos sp = PosOf(e.TargetId);
            Unit saved = _b.Find(e.UnitId);
            int sd = (saved != null && saved.IsAlly ? sp.X > PosOf(saved.Id).X : PosOf(_b.Hero.Id).X > sp.X) ? 1 : -1;
            if (sp.X + sd < 0 || sp.X + sd >= _b.Grid.W) sd = -sd;
            _shieldSide[e.TargetId] = sd;
            return 0f;
        }


        private static void LandWound(BattleEvent e, int index, bool sneak)
        {
            _wounded = true;
            HitWord w = HitWord.Wound(e, index > 0 ? _queue[index - 1] : default(BattleEvent), _beatCritId == e.UnitId).Value;
            LandFloat(w.Who, SneakWord(sneak, w.Text), w.Tint, w.Big);
        }

        private static float DamagedBeat(BattleEvent e, int index)
        {
            float time = 0f, shock = ShockLeft(e.UnitId);

            if (shock <= 0f && (BulletLanded(index, e.UnitId) || MeleeLanded(index, e.UnitId))) HitSound(e.Amount <= 0, _b.Find(e.UnitId));
            if (e.Amount > 0)
            {
                if (shock <= 0f)
                {
                    _beatShakeId = e.UnitId;
                    if (_strike != null && MeleeLanded(index, e.UnitId)) _strike.Wound(e.UnitId);
                    if (_slamFrom != null && MeleeLanded(index, e.UnitId)) KnockBack(e.UnitId, _slamFrom.Value);
                }

                bool sneak = _sneakHits.Contains(index);
                LandWound(e, index, sneak);
                if (index > 0 && _queue[index - 1].Type == EventType.TempSoak) ProbeLog.Line("[飘字] 临时生命后掉血，速度 " + Speed.ToString("0.0") + "：" + Floater.Snapshot());

                time = HitWord.HurtBeat;
            }
            else if (index > 0 && HitWord.Soaks(_queue[index - 1].Type) && _queue[index - 1].UnitId == e.UnitId)
            {
                time = 0.04f;
            }
            else
            {
                LandWound(e, index, _sneakHits.Contains(index));
                time = 0.20f;
            }
            _shieldSide.Remove(e.UnitId);
            return Mathf.Max(time, shock);
        }

        private static float ArmorHitBeat(BattleEvent e, int index)
        {


            LandWound(e, index, _sneakHits.Contains(index + 1) && _queue[index + 1].Amount <= 0);
            return HitWord.ArmorBeat;
        }

        private static float LinerSoakBeat(BattleEvent e, int index)
        {

            LandWound(e, index, false);
            return HitWord.ArmorBeat;
        }

        private static float PouredBeat(BattleEvent e, int index)
        {

            FxSay(PosOf(e.TargetId), Loc.T("nightrun.battle.float_pour", e.Amount), Ui.Warn);
            return 0.3f;
        }

        private static float TempSoakBeat(BattleEvent e, int index)
        {

            bool sneakHere = index + 1 < _queue.Count && _sneakHits.Contains(index + 1) && _queue[index + 1].Amount <= 0;
            LandWound(e, index, sneakHere);
            return HitWord.ArmorBeat;
        }

        private static float AimedBeat(BattleEvent e, int index)
        {
            FxSay(HitWord.Say(e).Value);
            return 0.18f;
        }

        private static float AimLostBeat(BattleEvent e, int index)
        {
            FxSay(HitWord.Say(e).Value);
            return 0.22f;
        }

        private static float BleedStartBeat(BattleEvent e, int index)
        {
            FxSay(HitWord.Say(e).Value);
            return 0.18f;
        }

        private static float BleedTickBeat(BattleEvent e, int index)
        {
            FxSay(HitWord.Say(e).Value);
            return 0.18f;
        }


        private static float DownBeat(BattleEvent e, int index)
        {
            bool last = !FastNow && LastFall(index);
            if (last) PushTo(PosOf(e.UnitId));
            float fall = Topple(e.UnitId, index, last ? LastFallFor : ToppleFor);
            return fall > 0f ? fall + 0.04f : 0.16f;
        }

        private static float PlayerDownBeat(BattleEvent e, int index)
        {
            return Mathf.Max(0.30f, Topple(e.UnitId, index) + 0.04f);
        }

        private static float GiveUpBeat(BattleEvent e, int index)
        {

            FxSay(PosOf(e.UnitId), Loc.T(e.Type == EventType.Surrendered ? "nightrun.battle.float_surrendered" : "nightrun.battle.float_fled"), Ui.Warn);
            DevGoneFloats++;
            return GoneHold;
        }


        private static float AlarmRunBeat(BattleEvent e, int index)
        {

            FxSay(PosOf(e.UnitId), Loc.T("nightrun.battle.float_alarm_run"), Ui.Bad, HitWord.OverIcon);
            return 0.45f;
        }

        private static float AlarmRungBeat(BattleEvent e, int index)
        {
            FxSay(e.To, Loc.T("nightrun.battle.float_alarm"), Ui.Bad);
            return 0.60f;
        }


        private static float ReinforceBeat(BattleEvent e, int index)
        {
            FxSay(e.To, Loc.T("nightrun.battle.float_reinforce"), Ui.Bad);
            return 0.30f;
        }

        private static float ReturnedBeat(BattleEvent e, int index)
        {
            FxSay(e.To, Loc.T("nightrun.battle.float_returned"), Ui.Warn);
            return 0.30f;
        }

        private static float AlarmCutBeat(BattleEvent e, int index)
        {
            FxSay(e.To, Loc.T("nightrun.battle.float_cut"), Ui.Dim);
            return 0.30f;
        }


        private static float HardCardBeat(BattleEvent e, int index)
        {
            string t = HardCardFloat(e);
            if (!string.IsNullOrEmpty(t)) FxSay(e.To, t, Ui.Bad);
            return 0.30f;
        }


        private static float AllySaidBeat(BattleEvent e, int index)
        {
            if (e.Note != null && !string.IsNullOrEmpty(e.Note.Sound)) PlayModSound(e.Note.Source, e.Note.Sound);
            return 0f;
        }

        private static float FeatureBeat(BattleEvent e, int index)
        {
            string t = ModText.Float(_b, e, Name, Obj);
            if (string.IsNullOrEmpty(t)) return 0f;
            FxSay(e.UnitId >= 0 ? PosOf(e.UnitId) : e.To, t, Ui.Warn);
            return 0.30f;
        }


        private static float StoleBeat(BattleEvent e, int index)
        {

            _beatLungeId = e.UnitId; _beatLungeAt = PosOf(e.TargetId);
            FxSay(PosOf(e.TargetId), Loc.T("nightrun.card.float_stolen", ItemKinds.Name((ItemKind)e.Amount)), Ui.Bad);
            Toast.Bad(Loc.T("nightrun.card.toast_stolen", Name(e.UnitId), ItemKinds.Name((ItemKind)e.Amount)));
            return 0.40f;
        }


        private static float EscapedBeat(BattleEvent e, int index)
        {

            int gone = e.UnitId;
            FxSay(PosOf(gone), Loc.T("nightrun.card.float_escaped"), Ui.Warn);
            PlayScreen.Later(GoneHold, index, ShowPart.Gone);
            FadeLeaving(gone);
            return GoneHold;
        }

        private static float PushedBeat(BattleEvent e, int index)
        {

            if (e.Amount == 0)
            {
                _beatMoveId = e.TargetId; _beatMoveFrom = e.From; _beatMoveCells = 1;
                _beatMovePath = new List<Pos> { e.From, e.To };
            }
            else
            {
                _beatShakeId = e.TargetId;
                FxSay(e.From, Loc.T("nightrun.skill.float_crash"), Ui.Warn);
            }
            return 0.30f;
        }

        private static float HobbledBeat(BattleEvent e, int index)
        {
            FxSay(PosOf(e.TargetId), Loc.T("nightrun.card.float_hobbled"), Ui.Bad);
            return 0.25f;
        }

        private static float WindUpBrokenBeat(BattleEvent e, int index)
        {
            FxSay(HitWord.Say(e).Value);
            return 0.35f;
        }

        private static float AttackBrokenBeat(BattleEvent e, int index)
        {
            if (e.Amount != 0) return NoBeat;
            FxSay(PosOf(e.UnitId), Loc.T("nightrun.card.attack_broken"), Ui.Dim, HitWord.OverIcon);
            return 0.35f;
        }

        private static float JunkBeat(BattleEvent e, int index)
        {

            _beatLungeId = e.UnitId; _beatLungeAt = e.To;
            if (e.Amount == 0) FxSayFloor(e.To, HitWord.Miss(e));
            return 0.35f;
        }

        private static float RalliedBeat(BattleEvent e, int index)
        {
            FxSay(PosOf(e.UnitId), Loc.T("nightrun.card.float_rallied"), Ui.Bad, HitWord.OverIcon);
            return 0.35f;
        }


        private static float GnawBeat(BattleEvent e, int index)
        {
            _beatGnawId = e.UnitId;
            DevGnawPlayed++;
            return Motion.GnawTime + 0.04f;
        }


        private static float BrokenOpenBeat(BattleEvent e, int index)
        {
            if (e.Amount != 2) return NoBeat;
            ShutterSound(true);
            return 0.25f;
        }

        private static float ShutterSwitchBeat(BattleEvent e, int index)
        {

            ShutterSound(e.Type == EventType.ShutterRaised);
            return 0.25f;
        }


        private static float ShutterFlipBeat(BattleEvent e, int index)
        {
            ShutterSound(true);
            return 0.45f;
        }


        private static void FinishPlayback()
        {
            if (!_playing || HoldForFoes()) return;
            PlayScreen.End();
            for (; _queueAt < _queue.Count; _queueAt++) { Note(_queue[_queueAt], After(_queueAt)); WriteHeld(_queueAt + 1); }
            bool enemyTurn = (_tailWait || _thought) && !FastNow;
            StopPlayback();


            if (_fast)
            {
                _fast = false;
                ProbeLog.Line("[战斗] 快进关（这一段放完）");
                if (_btnEnd != null) SetBtn(_btnEnd, Loc.T("nightrun.battle.btn_end"), true, false);
            }
            if (_b == null || _holder == null) return;
            if (!_b.IsOver) EnsureVisible(_b.Hero.Pos);
            RebuildSoon();
            Refresh(false);
            if (enemyTurn && !_b.IsOver)
            {
                StartIntro();
                if (!_introOn && Time.unscaledTime >= _clearedUntil) Banner(true);
            }
            if (!_b.IsOver) ProbeLog.Try("记敌情", LogEnemies);
            ReportEnd();
        }

        private static void StopPlayback()
        {
            _playing = false;
            _strikeWith = null;
            _thought = false;
            HideThinking();
            _queue.Clear();
            _queueAt = 0;
            _timed.Clear();
            _handled.Clear();
            _ringEarly.Clear();
            _volleyEarly.Clear();
            _burstEarly.Clear();
            _landAt.Clear(); _landEnd = -1;
            _gruntRush.Clear();
            _sneakHits.Clear();
            _peekId = -1;
            ClearBeat();
            FeelStop();
            ClearPaper();
            WriteHeld(int.MaxValue);
            _order = null;
            PlayScreen.End();
            PlayedOut();
        }


        private static void PlayedOut()
        {
            if (OnBattleEvent != null) ProbeLog.Try("战斗中同步护甲物品标签", OnBattleEvent);
            ProbeLog.Try("友方物品写回", () => AllyGear.Push("演完"));
        }


        internal static void After(float delay, Action act) { _timed.Add(new KeyValuePair<float, Action>(delay, act)); }






        private static void UpdateLogText() { if (_playing) NextFrame(FitLogText); else FitLogText(); }

        private static readonly Action FitLogText = () => { if (_logText != null) _logText.text = SideCol.FitLog(_logText, _log, true); };
    }
}
