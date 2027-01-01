using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal sealed class PonderMotion
    {
        internal float At;
        internal int Who;
        internal FigureAct Act;

        internal bool Fire;

        internal Pos? Toward;
        internal Pos From;

        internal int Hand = -1;

        internal int By = -1, ByHand = -1;
        internal bool Melee;

        internal bool Quick;
        internal ItemKind? Thrown;

        internal float Seconds;

        internal string Slot, Named;
        internal bool Left;
    }


    internal struct PonderPose
    {
        internal MotionDef Motion;
        internal int Frame, Hand;
        internal double Angle;
        internal ItemKind? Thrown;
        internal string Key { get { return Motion == null ? "" : Motion.Id + "/" + Frame + "/" + Angle + "/" + Hand + "/" + Thrown; } }
    }

    internal sealed partial class PonderFilm
    {
        internal readonly List<PonderMotion> Motions = new List<PonderMotion>();

        private float _fallen;
        private readonly Dictionary<string, FigureLook> _looks = new Dictionary<string, FigureLook>(StringComparer.Ordinal);


        internal FigureLook Look(Battle b, Unit u)
        {
            string key = u.Id + "|" + PonderScene.Held(u) + "|" + BattleView.Bloody(u) + "|" + Battle.ArmorDurOf(u);
            FigureLook look;
            if (_looks.TryGetValue(key, out look)) return look;
            return _looks[key] = BattleView.PonderLook(b, u);
        }

        private PonderBody LastBody(int id) { List<PonderBody> l; return Bodies.TryGetValue(id, out l) && l.Count > 0 ? l[l.Count - 1] : null; }

        private PonderMotion Move(int who, FigureAct act, Pos? toward, int hand = -1)
        {
            PonderBody b = LastBody(who);
            if (b == null) return null;
            var m = new PonderMotion { At = _t, Who = who, Act = act, From = b.Spot, Toward = toward, Hand = hand };
            Motions.Add(m);
            return m;
        }

        private Pos? Where(int id) { PonderBody b = LastBody(id); return b != null ? b.Spot : (Pos?)null; }


        private void Walk(BattleEvent e)
        {
            PonderBody last = LastBody(e.UnitId);
            if (last == null) return;
            float seconds = BattleView.PonderWalk(_now, last.Who, Math.Max(1, e.Amount));
            float start = _t;
            foreach (PonderMotion was in Motions)
                if (was.Who == e.UnitId && was.Act == FigureAct.Walk && was.At + was.Seconds > start) start = was.At + was.Seconds;
            PonderBody b = last.Copy(start);
            b.Spot = e.To;
            b.Walk = seconds;
            Bodies[e.UnitId].Add(b);
            Motions.Add(new PonderMotion { At = start, Who = e.UnitId, Act = FigureAct.Walk, From = e.From, Toward = e.To, Seconds = seconds });
            Busy(start + seconds);
        }


        private void Struck(int victim, BattleEvent cause)
        {
            PonderMotion m = Move(victim, FigureAct.Hit, null);
            if (m == null) return;
            m.Melee = FigureActs.Of(cause) == FigureAct.Strike;
            m.By = cause.UnitId;
            PonderMotion by = Motions.FindLast(x => x.Who == m.By && x.Act == FigureAct.Strike);
            m.ByHand = by != null ? by.Hand : -1;
            m.Quick = m.Melee && by != null && by.Quick;
        }


        private void Falls(int victim, int index)
        {
            PonderBody b = LastBody(victim), you = LastBody(Battle.HeroId);
            bool left = FacesLeft(victim, b.Spot, you.Spot);
            string slot = FigureActs.Death(_events, index, victim, b.Spot, ref left, _now.Find, id => Where(id) ?? b.Spot,
                ClassOf,
                behind => _now.Grid.InBounds(behind) && _now.Grid.Walkable(behind) && !OnFeet(behind));
            PonderMotion m = Move(victim, FigureAct.None, null);
            m.Slot = slot;
            m.Left = left;
            _fallen = Math.Max(_fallen, _t + 0.8f);
        }

        private bool OnFeet(Pos at)
        {
            foreach (List<PonderBody> l in Bodies.Values)
                if (l.Count > 0 && l[l.Count - 1].On && !l[l.Count - 1].Down && l[l.Count - 1].Spot == at) return true;
            return false;
        }


        internal static bool FacesLeft(int id, Pos at, Pos you) { return id != Battle.HeroId && at.X > you.X; }


        private static WeaponClass ClassOf(Unit by, int hand)
        {
            if (!by.IsAlly) return by.AttackClass;
            return FigureActs.MeleeClass(h => by.Hands[h] != null ? by.Hands[h].Weapon : null, by.Hands.Length, hand, 1, 0);
        }
    }

    internal sealed partial class PonderScene
    {
        private FigureLook LookOf(Unit u) { return _film.Look(Body(u.Id).In, u); }


        private Unit Standing(int id, Unit other)
        {
            PonderBody up = _film.Bodies[id].FindLast(b => b.At <= _t && !b.Down && !b.Who.Down);
            return up != null ? up.Who : other;
        }

        internal static double Angle(Pos from, Pos to) { return FigureView.Of(new Vector2(to.X - from.X, to.Y - from.Y)); }


        private float Since(int id)
        {
            List<PonderBody> l = _film.Bodies[id];
            for (int i = l.FindLastIndex(b => b.At <= _t); i > 0; i--)
                if (l[i].On && !l[i - 1].On) return l[i].At;
            return float.MinValue;
        }

        private PonderPose Pose(int id, FigureLook look, bool down, bool left)
        {
            var pose = new PonderPose { Hand = -1, Angle = left ? 180 : 0 };
            if (look == null) return pose;
            float since = Since(id);
            PonderMotion now = null, turn = null, fall = null;
            foreach (PonderMotion m in _film.Motions)
            {
                if (m.Who != id || m.At > _t || m.At < since) continue;
                if (m.Slot != null) { fall = m; continue; }
                if (now == null || m.At >= now.At) now = m;
                if (m.Toward != null && (turn == null || m.At >= turn.At)) turn = m;
            }
            if (down)
            {
                pose.Motion = look.Motion(fall != null ? fall.Slot : MotionSlots.Fall) ?? look.Motion(MotionSlots.Fall);
                if (pose.Motion == null) return pose;
                pose.Frame = fall != null ? pose.Motion.FrameAt(_t - fall.At) : pose.Motion.Frames - 1;
                if (fall != null) pose.Angle = fall.Left ? 180 : 0;
                return pose;
            }

            if (turn != null && (turn.Act != FigureAct.Walk || _t < turn.At + turn.Seconds)) pose.Angle = Angle(turn.From, turn.Toward.Value);
            if (now != null)
            {
                MotionDef m = MotionOf(now, look);
                float past = _t - now.At;
                if (m != null && past < (now.Act == FigureAct.Walk ? now.Seconds : m.Seconds))
                {
                    pose.Motion = m; pose.Frame = m.FrameAt(past);
                    pose.Hand = now.Act == FigureAct.Strike || now.Act == FigureAct.StrikeMiss ? look.Striker(now.Hand) : now.Hand;
                    pose.Thrown = now.Thrown;
                    return pose;
                }
            }
            pose.Motion = look.Stand;
            pose.Frame = look.Stand.FrameAt(Mathf.Max(0f, _t) + FigureActor.Breath(id));
            return pose;
        }

        private static MotionDef MotionOf(PonderMotion m, FigureLook look)
        {
            if (m.Fire) return look.Fire;
            switch (m.Act)
            {
                case FigureAct.Strike: return look.Strike(false, look.Striker(m.Hand), m.Quick, false, out _);
                case FigureAct.StrikeMiss: return look.Strike(true, look.Striker(m.Hand), m.Quick, false, out _);
                case FigureAct.Reload: return look.Reload;
                case FigureAct.Throw: return look.Motion(MotionSlots.Throw);
                case FigureAct.Hit: return look.Hit(m.Quick);
                case FigureAct.Walk: return look.Walk;
                case FigureAct.Named: return look.Named(m.Named);
                default: return null;
            }
        }


        private Vector2 Nudge(int id, FigureLook look)
        {
            PonderMotion m = _film.Motions.FindLast(x => x.Who == id && x.At <= _t && (x.Act == FigureAct.Hit || x.Act == FigureAct.Strike || x.Act == FigureAct.StrikeMiss));
            if (m == null) return Vector2.zero;
            float past = _t - m.At;
            if (m.Act == FigureAct.Hit)
            {
                PonderBody by = m.Melee ? Body(m.By) : null;
                FigureLook theirs = by != null ? LookOf(Standing(m.By, by.Who)) : null;
                if (theirs != null && !m.Quick && theirs.Slams(theirs.Striker(m.ByHand)))
                    return past < BattleView.KnockTime ? Toward(by.Spot, m.From) * (_cell * BattleView.KnockStep * DodgeStep.Out(past / BattleView.KnockTime)) : Vector2.zero;
                return past < Motion.ActTime ? new Vector2(Motion.ShakeAt(past / Motion.ActTime, Motion.HalfTurns, _cell * BattleView.ShakeStep), 0f) : Vector2.zero;
            }
            if (look != null || m.Toward == null || past >= Motion.ActTime) return Vector2.zero;
            return Toward(m.From, m.Toward.Value) * (_cell * BattleView.LungeStep * Mathf.Sin(past / Motion.ActTime * Mathf.PI));
        }

        private static Vector2 Toward(Pos from, Pos to) { return new Vector2(Math.Sign(to.X - from.X), Math.Sign(to.Y - from.Y)); }
    }
}
