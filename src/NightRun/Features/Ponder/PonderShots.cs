using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{



    internal sealed class PonderBullet : PonderCue
    {
        internal float Stop, Go = float.MaxValue;
        internal int Foe, Pierce;
        internal ShotPath Path;
        internal double GuardUsed, EffUsed;
        internal readonly List<KeyValuePair<float, double>> Values = new List<KeyValuePair<float, double>>();

        private float Near { get { return Mathf.Clamp(1f - 1.04f / Path.Cells, 0.35f, 1f); } }

        internal float Held { get { return Near * Path.Fly; } }
        internal float Clock(float t) { return t < Go ? Held * PonderScene.Ease((t - At) / (Stop - At)) : Held + t - Go; }
    }


    internal sealed class PonderShot : PonderCue
    {
        internal ShotPath Path;
        internal PonderBullet Hung;
        internal float Wait;
        internal float Clock(float t) { return Hung != null ? Hung.Clock(t) - Wait : t - At; }
    }

    internal sealed class PonderShell
    {
        internal BattleEvent Of;
        internal ShotSpot From;
        internal List<BattleEvent> Pellets = new List<BattleEvent>();
        internal List<ShotPath> Paths;
        internal List<int> Fan = new List<int>();
        internal float[] Lands;
        internal float Longest;
        internal int End;
    }
    internal sealed class PonderFlash : PonderCue { internal ShotSpot From, To; internal float Big; internal bool AtMuzzle; }
    internal sealed class PonderSpark : PonderCue { internal ShotSpot Spot, From; }

    internal struct PonderScar { internal float At; internal BattleView.ShotScar Of; }

    internal sealed class PonderGhost : PonderCue { internal int Who; internal float Step; }

    internal sealed class PonderPeek : PonderCue { internal int Who; internal Vector2 To; internal float Back = float.MaxValue; }
    internal sealed class PonderArc : PonderCue { internal Pos From, To; internal ItemKind Kind; }


    internal sealed class PonderFloat : PonderCue { internal Pos On; internal HitWord Word; internal Floater.Line? Line; internal Vector2 Corner; }

    internal sealed partial class PonderFilm
    {
        internal readonly List<PonderBullet> Bullets = new List<PonderBullet>();
        internal readonly List<PonderShot> Shots = new List<PonderShot>();
        internal readonly List<PonderFlash> Flashes = new List<PonderFlash>();
        internal readonly List<PonderSpark> Sparks = new List<PonderSpark>();
        internal readonly List<PonderScar> Scars = new List<PonderScar>();

        internal readonly List<float> Wipes = new List<float>();
        internal readonly List<PonderGhost> Ghosts = new List<PonderGhost>();
        internal readonly List<PonderPeek> Peeks = new List<PonderPeek>();
        internal readonly List<PonderArc> Arcs = new List<PonderArc>();
        internal readonly List<PonderFloat> Floats = new List<PonderFloat>();


        private List<BattleEvent> _events;
        private ShownOrder _order;
        private BattleEvent? _cause;
        private float _busy, _hit, _pace;
        private int _hand, _spent, _groupEnd;
        private bool _band;
        private ShotVolley _opening;
        private PonderPeek _peek;
        private readonly Dictionary<int, float> _lands = new Dictionary<int, float>();
        private readonly Dictionary<int, KeyValuePair<float, int>> _chain = new Dictionary<int, KeyValuePair<float, int>>();
        private readonly System.Random _dice = new System.Random(1667);
        private int _hungAt;
        private PonderShell _hungShell;


        private void At(float when, Action act) { float was = _t; _t = when; act(); _t = was; }


        private void Attack(PonderAct act, PonderStep s, float pace)
        {
            Begin(act, pace);
            _spent = 0; _opening = null; _peek = null;
            int first = s.Slow > 0 && _hung == null ? Opener() : -1;
            if (first >= 0) { Hang(act, first, s.Slow); return; }
            float began = _t;
            Play(0);
            _busy = Mathf.Max(_busy, began + pace);
            Settle();
            Snap(act.After, _cause == null);
            if (_cause == null) _t += Mathf.Max(0.2f, 0.6f - (_t - began));
            else if (pace == 0f) _t += 0.4f;
        }


        private int Opener()
        {
            int i = _events.FindIndex(e => e.Type == EventType.MeleeHit || e.Type == EventType.ShotgunBlast || PonderHit.IsShot(e));
            if (i < 0 || _events[i].Type == EventType.MeleeHit) return -1;
            var shots = new List<int> { i };
            if (_events[i].Type == EventType.ShotgunBlast) _order.BlastFan(i, shots);
            int hit = shots.FindIndex(j => _events[j].Report.Hurt);
            return hit >= 0 ? shots[hit] : -1;
        }

        private void Begin(PonderAct act, float pace)
        {
            _order = new ShownOrder(act.After, 0);
            _events = new List<BattleEvent>();
            foreach (int ev in _order.Queue) _events.Add(act.Events[ev]);
            _pace = pace;
            _busy = _hit = _t;
            _hand = act.Enemy ? -1 : act.Do.Hand;
            _groupEnd = -1;
            _band = false;
            _cause = null;
            _lands.Clear();
            _chain.Clear();
        }


        private void Settle() { _t = Mathf.Max(_t, _busy); }

        private void Busy(float until) { _busy = Mathf.Max(_busy, until); }


        private void Play(int from)
        {
            for (int i = from; i < _events.Count; i++)
            {
                BattleEvent e = _events[i];
                if (PonderHit.IsShot(e)) { Bullet(e, i); continue; }
                switch (e.Type)
                {
                    case EventType.DualShot: _hand = e.Amount; continue;
                    case EventType.ShotgunBlast: Blast(e, i); continue;
                    case EventType.BandShot: Band(e, i); continue;
                    case EventType.BandDone: _band = false; _groupEnd = i; continue;
                    case EventType.ArmorHit: case EventType.LinerSoak: case EventType.TempSoak: case EventType.Damaged: case EventType.BleedTick: Wound(e, i); continue;
                    case EventType.UnitDown: case EventType.PlayerDown: Down(e, i); continue;
                }
                switch (FigureActs.Of(e))
                {
                    case FigureAct.Walk: if (_cause != null) Settle(); Walk(e); break;
                    case FigureAct.Strike: case FigureAct.StrikeMiss: Settle(); Strike(e); break;
                    case FigureAct.Reload: Settle(); Move(e.UnitId, FigureAct.Reload, null); Busy(_t + 0.26f); break;
                    case FigureAct.Throw: Settle(); Throw(e); break;
                    case FigureAct.Named: PonderMotion m = Move(e.UnitId, FigureAct.Named, null); if (m != null) m.Named = e.Note.Motion; break;
                }
                HitWord? w = HitWord.Say(e);
                if (w != null) At(Mathf.Max(_t, _hit) + (e.Type == EventType.Ached || e.Type == EventType.Crashed ? HitWord.AcheLag : 0f), () => Say(w.Value));
            }
        }

        private void Say(HitWord w)
        {
            Pos? on = Where(w.Who);
            if (on != null) Say(w, on.Value);
        }

        private void Say(HitWord w, Pos on) { Floats.Add(new PonderFloat { At = _t, End = _t + ShotArt.FloatLife, On = on, Word = w }); }




        private void Bullet(BattleEvent e, int i)
        {
            float land, result;
            if (_lands.TryGetValue(i, out land)) result = land;
            else if (_band) { land = result = _hit; Landed(e, ShotSpot.Chest(e.From), land); }
            else
            {
                KeyValuePair<float, int> next;
                bool chained = _chain.TryGetValue(i, out next);
                if (!chained) Settle();
                else if (next.Value >= 0) _hand = next.Value;
                if (!chained) _peek = null;
                float at = chained ? next.Key : _t + Peek(e);
                if (!chained) Chain(i, at);
                ShotPath path = PathOf(e, i);
                WeaponSpec gun = e.Report.Volley.Gun;
                Fire(at, e.UnitId, gun, path.From, path.To, Where(e.TargetId) ?? e.To, 1f);
                Shots.Add(new PonderShot { At = at, End = at + path.Fly + ShotArt.TrailFade, Path = path });
                land = at + path.Fly;
                result = at + path.Lands;
                Landed(e, path.From, land);
                Spend(at, e.Report);
                Back(land);
            }
            _cause = e;
            _hit = Mathf.Max(_hit, result);
            Busy(land);
            if (Missed(e)) At(result, () => Miss(e, e.From));
        }

        private static bool Missed(BattleEvent e) { return e.Type == EventType.ShotMiss || e.Type == EventType.EnemyShotMiss || e.Type == EventType.MeleeMiss || e.Type == EventType.EnemyMiss; }


        private void Chain(int i, float at)
        {
            var bullets = new List<int>();
            var hands = new List<int>();
            _groupEnd = _order.BurstGroup(i, false, bullets, hands);
            for (int k = 0; k < bullets.Count; k++) _chain[bullets[k]] = new KeyValuePair<float, int>(at + (k + 1) * ShotPath.BurstGap, hands[k]);
        }


        private ShotPath PathOf(BattleEvent e, int i)
        {
            return ShotPath.Of(_now, e, i + 1 < _events.Count ? _events[i + 1] : default(BattleEvent), id => Where(id) ?? e.To, at => Muzzle(e.UnitId, e.From, at));
        }


        private int HandOf(int who) { return who == Battle.HeroId ? _hand : -1; }

        private ShotSpot Muzzle(int who, Pos from, Pos aim)
        {
            PonderBody b = LastBody(who);
            FigureLook look = Look(b.In, b.Who);
            Vector2? tip = look != null ? BattleView.PonderTip(look, b.In, b.Who, PonderScene.Angle(b.Spot, aim), HandOf(who)) : null;
            return ShotPath.Muzzle(b.Spot, from, tip, HandOf(who));
        }

        private WeaponSpec GunOf(int who)
        {
            Unit u = _now.Find(who);
            return who == Battle.HeroId ? u.Hands[_hand].Weapon : u.Gun.Weapon;
        }


        private void Fire(float at, int who, WeaponSpec gun, ShotSpot from, ShotSpot to, Pos aim, float big)
        {
            PonderBody b = LastBody(who);
            FigureLook look = Look(b.In, b.Who);
            MotionDef fire = look != null ? look.Fire : null;
            At(at, () =>
            {
                Move(who, FigureAct.None, aim, HandOf(who)).Fire = true;
                Sound(() => BattleView.PonderShot(gun));
            });
            foreach (int frame in fire != null ? fire.Flash : new[] { 0 })
            {
                float lit = at + frame * MotionDef.FrameTime;
                ShotArt.Discharge(gun, () =>
                {
                    Vector2 shell = BattleView.CasingAt(_dice);
                    Scars.Add(new PonderScar { At = lit, Of = new BattleView.ShotScar { Mark = NightRunBuiltIn.OwnMarks.Case, Cell = b.Spot, X = shell.x, Y = shell.y } });
                }, () => Flashes.Add(new PonderFlash { At = lit, End = lit + ShotArt.FlashTime, From = from, To = to, Big = big, AtMuzzle = fire != null }));
            }
        }


        private void Spend(float at, ShotReport r)
        {
            if (r.Volley.ShooterId != Battle.HeroId || _opening != null && _opening != r.Volley) return;
            _opening = r.Volley;
            At(at, () => Loaded(++_spent, r));
        }


        private float Peek(BattleEvent e)
        {
            Pos stand = LastBody(e.UnitId).Spot;
            if (e.From == stand) return 0f;
            _peek = new PonderPeek { At = _t, Back = _t, Who = e.UnitId, To = new Vector2(e.From.X - stand.X, e.From.Y - stand.Y) * ShotPath.PeekReach };
            Peeks.Add(_peek);
            return ShotPath.PeekOut;
        }


        private void Back(float land)
        {
            if (_peek == null) return;
            _peek.Back = Mathf.Max(_peek.Back, land);
            _peek.End = _peek.Back + ShotPath.PeekBack;
        }


        private void Landed(BattleEvent e, ShotSpot from, float at)
        {
            BattleView.ShotScar? s = BattleView.PonderScarOf(_now, e, id => Where(id) ?? e.To);
            if (s == null) return;
            if (s.Value.Mark != null) Scars.Add(new PonderScar { At = at, Of = s.Value });
            if (s.Value.Sparks) Sparks.Add(new PonderSpark { At = at, End = at + ShotArt.SplashTime, Spot = s.Value.Spot, From = from });
        }


        private void Miss(BattleEvent e, Pos from)
        {
            PonderBody b = LastBody(e.TargetId);
            if (b == null || b.Down) return;
            if (e.Outcome == (int)ShotOutcome.Dodge && !Ghosts.Exists(g => g.Who == e.TargetId && g.On(_t)))
                Ghosts.Add(new PonderGhost { At = _t, End = _t + BattleView.GhostLife, Who = e.TargetId, Step = BattleView.GhostStep((b.Spot.X - from.X) * FigureLook.CellPixels) });
            Say(HitWord.Miss(e));
        }


        private void Blast(BattleEvent e, int i)
        {
            Settle();
            _peek = null;
            float at = _t + Peek(e);
            PonderShell s = Shell(i);
            Loose(s, at, null);
            Lands(s, at);
        }

        private PonderShell Shell(int i)
        {
            var s = new PonderShell { Of = _events[i] };
            s.From = Muzzle(s.Of.UnitId, s.Of.From, s.Of.To);
            for (int j = i + 1; j < _events.Count && _events[j].Type == EventType.ShotgunPellet; j++) s.Pellets.Add(_events[j]);
            s.Paths = s.Pellets.ConvertAll(p => ShotPath.OfPellet(p, s.From));
            s.End = _order.BlastFan(i, s.Fan);
            s.Lands = ShotPath.PelletLands(s.Pellets, s.From, s.Fan.ConvertAll(j => _events[j].TargetId), s.Fan.ConvertAll(j => !Missed(_events[j])),
                s.Fan.ConvertAll(j => ShotSpot.Chest(Where(_events[j].TargetId) ?? _events[j].To)), out s.Longest);
            return s;
        }


        private void Loose(PonderShell s, float at, PonderBullet hung)
        {
            if (s.Of.Barrel == 0) Fire(at, s.Of.UnitId, GunOf(s.Of.UnitId), s.From, ShotSpot.Chest(s.Of.To), s.Of.To, ShotArt.BigFlash);
            for (int k = 0; k < s.Paths.Count; k++)
            {
                float wait = ShotPath.PelletWait(k);
                Shots.Add(new PonderShot { At = hung != null ? at : at + wait, End = hung != null ? float.MaxValue : at + wait + s.Paths[k].Fly + ShotArt.TrailFade, Path = s.Paths[k], Hung = hung, Wait = wait });
            }
            if (s.Fan.Count > 0) Spend(at, _events[s.Fan[0]].Report);
        }


        private void Lands(PonderShell s, float at)
        {
            for (int k = 0; k < s.Fan.Count; k++) _lands[s.Fan[k]] = at + s.Lands[k];
            for (int k = 0; k < s.Paths.Count; k++) Landed(s.Pellets[k], s.Paths[k].From, at + ShotPath.PelletWait(k) + s.Paths[k].Fly);
            _groupEnd = s.End;
            _cause = s.Of;
            Busy(at + s.Longest);
            Back(at + s.Longest);
        }


        private void Band(BattleEvent e, int i)
        {
            Settle();
            ShotSpot from = Muzzle(e.UnitId, e.From, e.To);
            var path = new ShotPath(from, ShotPath.BandEnd(_now, from, e.To, i + 1 < _events.Count ? _events[i + 1].Type : EventType.BandDone, i));
            Fire(_t, e.UnitId, GunOf(e.UnitId), from, path.To, e.To, 1f);
            Shots.Add(new PonderShot { At = _t, End = _t + path.Fly + ShotArt.TrailFade, Path = path });
            if (e.UnitId == Battle.HeroId) Loaded(++_spent, null);
            _cause = e;
            _band = true;
            _groupEnd = int.MaxValue;
            _hit = _t + path.Fly;
            Busy(_hit + 0.03f);
        }


        private void Strike(BattleEvent e)
        {
            bool quick = BattleView.PonderQuick(_now, LastBody(e.UnitId).Who, e.Hand, e.Light);
            Move(e.UnitId, FigureActs.Of(e), Where(e.TargetId), e.Hand).Quick = quick;
            _cause = e;
            _hit = _t + (quick ? BattleView.LightContact : BattleView.SlamContact);
            Busy(Mathf.Max(_hit, _t + (_pace > 0f ? _pace : 0.6f)));
            if (Missed(e)) Miss(e, Where(e.UnitId) ?? e.From);
        }


        private void Throw(BattleEvent e)
        {
            var kind = (ItemKind)e.Amount;
            PonderBody b = LastBody(e.UnitId);
            FigureLook look = Look(b.In, b.Who);
            MotionDef m = look != null ? look.Motion(MotionSlots.Throw) : null;
            Move(e.UnitId, FigureAct.Throw, e.To).Thrown = kind;
            float go = _t + (m != null ? m.Empties * MotionDef.FrameTime : 0f), land = go + BattleView.ArcFly;
            Arcs.Add(new PonderArc { At = go, End = land + ShotArt.ArcRest, From = e.From, To = e.To, Kind = kind });
            At(land, () => Say(HitWord.Thrown(kind), e.To));
            Busy(land + 0.05f);
            Settle();
        }




        private void Wound(BattleEvent e, int i)
        {
            PonderBody last = LastBody(e.UnitId);
            if (last == null) return;
            bool blood = e.Type == EventType.Damaged || e.Type == EventType.BleedTick;
            if (_cause == null || e.Type == EventType.BleedTick) Settle();
            _hit = Mathf.Max(_t, _hit);
            At(_hit, () =>
            {
                PonderBody b = last.Copy(_t);
                if (blood) b.Hp = Math.Max(0, b.Hp - e.Amount);
                else if (e.Type == EventType.TempSoak) b.Temp = Math.Max(0, b.Temp - e.Amount);
                else b.Dur = Math.Max(0, b.Dur - e.Amount);
                Bodies[e.UnitId].Add(b);
                HitWord? w = HitWord.Say(e) ?? HitWord.Wound(e, i > 0 ? _events[i - 1] : default(BattleEvent), false);
                if (w != null) Say(w.Value);
                if (e.Type != EventType.Damaged || _cause == null) return;
                bool armor = e.Amount <= 0;
                Sound(() => BattleView.PonderHit(last.In, last.Who, armor));
                if (!armor) Struck(e.UnitId, _cause.Value);
            });
            if (i >= _groupEnd && _pace == 0f && e.Amount > 0) _hit += blood ? HitWord.HurtBeat : HitWord.ArmorBeat;
            Busy(_hit);
        }

        private void Down(BattleEvent e, int i)
        {
            PonderBody last = LastBody(e.UnitId);
            if (last == null) return;
            if (_cause == null) Settle();
            At(Mathf.Max(_t, _hit), () =>
            {
                PonderBody b = last.Copy(_t);
                b.Down = true;
                Bodies[e.UnitId].Add(b);
                Sound(() => BattleView.PonderFall(last.In, last.Who));
                Falls(e.UnitId, i);
                if (!TurretBuild.Is(b.Who)) Scars.Add(new PonderScar { At = _t, Of = BattleView.PoolOf(b.Spot) });
                Busy(_t + BattleView.ToppleFor);
            });
        }




        private void Hang(PonderAct act, int i, int lines)
        {
            BattleEvent e = _events[i];
            ShotReport r = e.Report;
            int pierce = ArmorDefs.StrikeOf(r.Volley.Gun, r.Volley.Rounds, _now.Cfg).Pierce, blast = _events.FindLastIndex(i, x => x.Type == EventType.ShotgunBlast);
            _hungAct = act; _hungFor = lines;
            _hungAt = blast >= 0 ? blast : i;
            _hungShell = blast >= 0 ? Shell(blast) : null;
            float at = _t + Peek(e);
            ShotPath path = blast >= 0 ? _hungShell.Paths[Math.Max(0, _hungShell.Pellets.FindIndex(p => p.TargetId == r.VictimId))] : PathOf(e, i);
            _hung = new PonderBullet { At = at, Stop = at + Creep, End = float.MaxValue, Foe = r.VictimId, Pierce = pierce, Path = path };
            double after;
            ArmorKit.Show(_now.Find(r.VictimId).Kit, r.Raw, pierce, _now.Cfg, out _hung.GuardUsed, out _hung.EffUsed, out after);
            _hung.Values.Add(new KeyValuePair<float, double>(at, r.Raw));
            Bullets.Add(_hung);
            if (blast >= 0) Loose(_hungShell, at, _hung);
            else
            {
                Fire(at, e.UnitId, r.Volley.Gun, path.From, path.To, Where(e.TargetId) ?? e.To, 1f);
                Shots.Add(new PonderShot { At = at, End = float.MaxValue, Path = path, Hung = _hung });
                Spend(at, r);
            }
            _t = at + Creep;
        }

        private void Drop()
        {
            Begin(_hungAct, 0f);
            _hung.Go = _t;
            float at = _t - _hung.Held;
            _hung.End = at + _hung.Path.Fly + ShotArt.TrailFade;
            if (_hungShell != null) Lands(_hungShell, at);
            else
            {
                _cause = _events[_hungAt];
                Chain(_hungAt, _t);
                _hit = at + _hung.Path.Fly;
                Landed(_cause.Value, _hung.Path.From, _hit);
                Busy(_hit);
                Back(_hit);
            }
            Play(_hungAt + 1);
            Settle();
            Snap(_hungAct.After);
            _t += Land;
            _hung = null;
        }
    }

    internal sealed partial class PonderScene
    {
        private PonderPaint _fx;
        private readonly List<Rect> _heads = new List<Rect>();
        private readonly Dictionary<int, List<KeyValuePair<Image, Color>>> _skins = new Dictionary<int, List<KeyValuePair<Image, Color>>>();


        private float Ox { get { return FeetX(new Pos(0, 0)) - _cell / 2f; } }
        private float Oy { get { return FeetY(new Pos(0, 0)) - _cell; } }


        private RectTransform Clipped(RectTransform root, string name)
        {
            RectTransform clip = Ui.Rect(root, "clip", Floor.x, Floor.y, Floor.width, Floor.height);
            clip.gameObject.AddComponent<RectMask2D>();
            return Ui.Rect(clip, name, -Floor.x, -Floor.y, 0f, 0f);
        }


        private void Scars()
        {
            float since = _film.Wipes.FindLast(w => w <= _t);
            List<PonderScar> now = _film.Scars.FindAll(s => s.At <= _t && s.At >= since);
            if (now.Count == 0) return;
            _p.Group("scars", since + "|" + now.Count + "|" + SnapKey, 0f, 0f, 1f, root => BattleView.PonderScars(Clipped(root, "scars"), _snap.In, _cell, Ox, Oy, now.ConvertAll(s => s.Of)));
        }

        private const float LineCell = 72f;


        private void Fx()
        {
            _p.Group("fx", "", 0f, 0f, 1f, root => _fx = new PonderPaint(Clipped(root, "fx")));
            _fx.Begin();
            var pen = new FlatPen(_fx, Ox, Oy, _cell, _cell / LineCell);
            foreach (PonderFlash f in _film.Flashes) if (f.On(_t)) ShotArt.Flash(pen, f.From, f.To, f.Big, f.AtMuzzle, _t - f.At);
            foreach (PonderShot s in _film.Shots) if (s.On(_t) && s.Clock(_t) >= 0f) ShotArt.Bullet(pen, s.Path, s.Clock(_t));
            foreach (PonderSpark s in _film.Sparks) if (s.On(_t)) ShotArt.Splash(pen, ShotArt.Fire, s.Spot, s.From, _t - s.At);
            foreach (PonderArc a in _film.Arcs)
            {
                if (!a.On(_t)) continue;
                float alpha, size = _cell * 0.5f;
                Vector2 at = ShotArt.Arc(Cell(a.From).center, Cell(a.To).center, _cell, _t - a.At, BattleView.ArcFly, out alpha);
                Sprite pic = BattleView.ThrowIcon(a.Kind);
                if (pic != null) _fx.Picture(new Rect(at.x - size / 2f, at.y - size / 2f, size, size), pic, new Color(1f, 1f, 1f, alpha));
            }
            _fx.End();
        }


        private void Number(PonderBullet b)
        {
            if (_t >= b.Go) return;
            KeyValuePair<float, double> now = b.Values.FindLast(v => v.Key <= _t);
            int i = b.Values.IndexOf(now);
            float n = (float)(i > 0 ? b.Values[i - 1].Value + (now.Value - b.Values[i - 1].Value) * Ease((_t - now.Key) / Settle) : now.Value);

            var pen = new FlatPen(_p, Ox, Oy, _cell, 1f);
            Vector2 at = ShotArt.Tip(pen, b.Path, b.Clock(_t)).At;
            Rect all = new Rect(at.x - 40f, at.y - 46f, 80f, 58f), text = new Rect(at.x - 50f, at.y - 44f, 100f, 32f);
            List<PonderShot> shell = _film.Shots.FindAll(s => s.Hung == b);
            if (shell.Count > 1)
            {
                foreach (PonderShot s in shell)
                {
                    Vector2 h = ShotArt.Tip(pen, s.Path, Mathf.Max(0f, s.Clock(_t))).At;
                    all = Rect.MinMaxRect(Mathf.Min(all.xMin, h.x - 10f), Mathf.Min(all.yMin, h.y - 10f), Mathf.Max(all.xMax, h.x + 10f), Mathf.Max(all.yMax, h.y + 10f));
                }
                float side = b.Path.To.X >= b.Path.From.X ? 1f : -1f;
                text = new Rect((side > 0f ? all.xMax : all.xMin) - 50f, at.y - 16f, 100f, 32f);
            }
            _p.Text(text, 26f, TextAlignmentOptions.Center, Ui.Warn, Num(n));
            if (_t >= b.Stop) _solid.Add(all);
        }


        private void Float(PonderFloat f, int i)
        {
            RectTransform at = _p.Group("float:" + i, "", 0f, 0f, 1f, root =>
            {
                float tw, th;
                Floater.Write(root, f.Word.Text, f.Word.Tint, _cell, f.Word.Big, out tw, out th);
                if (f.Line != null) return;
                List<Floater.Line> others = _film.Floats.FindAll(o => o != f && o.Line != null && o.On(f.At)).ConvertAll(o => { Floater.Line l = o.Line.Value; l.Age = f.At - o.At; return l; });

                foreach (PonderFlash l in _film.Flashes)
                    if (l.AtMuzzle && l.End > f.At && l.At < f.End)
                    {

                        Vector2 m = FlatPen.Put(l.From, Ox, Oy, _cell), way = (FlatPen.Put(l.To, Ox, Oy, _cell) - m).normalized;
                        float px = ShotArt.Block(_cell, l.Big);
                        m += way * px * 3f;
                        others.Add(new Floater.Line { X = m.x, Y = m.y, W = px * 6f, H = px * 6f });
                    }
                Floater.Spot s = BattleView.PonderSpot(_snap.In, _cell, Ox, Oy, new Rect(Floor.x, HeadRoom, Floor.width, Floor.yMax - HeadRoom), _heads, others, f.On, tw, th * Floater.GlyphH);
                f.Corner = Floater.Corner(s.At, _cell, f.Word.Big);
                f.Line = new Floater.Line { X = s.At.x, Y = s.At.y - _cell * 0.5f, W = tw, H = th * Floater.GlyphH, Rise = s.Rise };
            });
            at.anchoredPosition = new Vector2(f.Corner.x, f.Line.Value.Rise * ShotArt.FloatUp(_t - f.At) - f.Corner.y);
            at.GetComponent<CanvasGroup>().alpha = _p.Alpha * ShotArt.FloatAlpha(_t - f.At);
        }

        private const float HeadRoom = 110f;


        private void Ghosts(int id)
        {
            float now = _t, keep = _p.Alpha;
            foreach (PonderGhost g in _film.Ghosts)
            {
                if (g.Who != id || !g.On(now)) continue;
                _t = g.At;
                Drawn d = FigureAt(id);
                Vector2 feet = Shown(id);
                _t = now;
                for (int i = 0; i < BattleView.GhostCount; i++)
                {
                    _p.Alpha = keep * BattleView.GhostAlpha(i, _t - g.At);
                    _p.Group("ghost:" + id + ":" + i, g.At + "|" + d.Look, feet.x + g.Step * BattleView.GhostBack(i) * _cell, feet.y, 1f, root =>
                    {
                        d.Build(root);
                        foreach (Image img in root.GetComponentsInChildren<Image>()) img.color *= BattleView.GhostTint;
                    });
                }
            }
            _p.Alpha = keep;
        }


        private Vector2 Dodged(int id)
        {
            Vector2 off = Vector2.zero;
            foreach (PonderGhost g in _film.Ghosts) if (g.Who == id && g.On(_t)) off.x += g.Step * _cell * DodgeStep.Out((_t - g.At) / BattleView.GhostLife);
            PonderPeek p = _film.Peeks.FindLast(x => x.Who == id && x.On(_t));
            if (p != null) off += p.To * (_cell * ShotPath.Peeked(_t - p.At, p.Back - p.At));
            return off;
        }


        private void Redden(int id)
        {
            PonderMotion hurt = _film.Motions.FindLast(m => m.Who == id && m.Act == FigureAct.Hit && m.At <= _t);
            float past = hurt != null ? _t - hurt.At : float.MaxValue;
            foreach (KeyValuePair<Image, Color> k in _skins[id]) k.Key.color = past < ShotArt.RedTime ? ShotArt.Red(k.Value, past, 0f) : k.Value;
        }
    }
}
