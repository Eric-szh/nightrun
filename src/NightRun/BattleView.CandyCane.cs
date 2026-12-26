using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{
    internal static partial class BattleView
    {





        private const int SkillPickCane = 16;
        private static Action _caneDone;
        internal static bool DevHooking { get { return _trapMode == SkillPickCane; } }


        internal static bool BeginCane(Action done)
        {
            if (!PlayScreen.Fighting) return false;
            if (RefuseWhilePlaying("nightrun.battle.busy_use", ItemKinds.Name(ItemKind.CandyCane))) return false;
            HeroFirst();
            CloseMenu();
            ClearPending();
            ActionQuote? no = null;
            int can = 0;
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly || u.Down) continue;
                ActionQuote q = PlayScreen.Asked.Quote(Mine(BattleAction.CandyCane(u.Id)));
                if (q.Allowed) can++;
                else if (q.ShortOfPoints) no = q;
            }
            if (can == 0 && no.HasValue)
            {
                _hint = WhyText.Of(no.Value, BattleAction.CandyCane(-1));
                Refresh(false);
                return false;
            }
            _trapMode = SkillPickCane;
            _caneDone = done;
            _hint = Loc.T("nightrun.battle.cane_pick", _b.CaneAp);
            ProbeLog.Line("[战斗] 拐杖糖选人：能勾 " + can + " 人");
            Refresh(false);
            return true;
        }


        private static void ClearCane() { _caneDone = null; }


        private static string CaneWhy(Unit u)
        {
            BattleAction a = BattleAction.CandyCane(u.Id);
            return WhyText.Of(PlayScreen.Asked.Quote(Mine(a)), a) + Loc.T("nightrun.skill.cancel_note");
        }


        private static void CaneGo(Unit u)
        {
            BattleAction a = BattleAction.CandyCane(u.Id);
            if (!PlayScreen.Asked.Quote(Mine(a)).Allowed) { _hint = CaneWhy(u); Refresh(false); return; }
            Action done = _caneDone;
            ProbeLog.Line("[战斗] 拐杖糖勾：" + Name(u.Id));
            if (Do(a, Loc.T("nightrun.skill.why_fail")) && done != null) ProbeLog.Try("拐杖糖勾完换成断掉的", done);
        }


        private static void DrawCanePreview(Unit picked)
        {
            Unit t = _hoverX >= 0 ? _b.UnitAt(new Pos(_hoverX, _hoverY)) : null;
            if (t == null || t.IsAlly || t.Down) t = picked;
            if (t == null) return;
            BattleAction a = BattleAction.CandyCane(t.Id);
            ActionQuote q = PlayScreen.Asked.Quote(Mine(a));
            if (!q.Allowed)
            {
                Badge(t.Pos, Loc.T("nightrun.battle.cane_cannot"), WhyText.Of(q, a), Ui.Bad);
                return;
            }
            ActionForecast f = PickSeen(a);
            if (f.Cane == null) return;
            _badgeKeepMore.Clear();
            if (f.Cane.Cells > 0) ShiftArrow(f.Cane.From, f.Cane.To, Ui.Cyan);
            int stun = 0;
            foreach (HitForecast h in f.Hits) if (h.OnId == t.Id) stun += h.Plain.StunTurns;
            try { Badge(t.Pos, Loc.T("nightrun.battle.gives_stun", stun), t == picked ? Loc.T("nightrun.battle.badge_confirm_ap", _b.CaneAp) : "", Ui.Good, Loc.T("nightrun.battle.cane_shield")); }
            finally { _badgeKeepMore.Clear(); }
        }


        private static float CaneBeat(BattleEvent e)
        {
            _beatLungeId = e.UnitId;
            _beatLungeAt = e.To;
            PlayMine("拐杖糖", "swing_blunt_a");
            Pos stop = CaneStop(e);
            CaneThrow.Spawn(_fxLayer, e.UnitId, e.TargetId, e.From, e.To, stop, _ox, _oy, _cell);
            int who = e.TargetId;
            After(CaneThrow.Fly, () => { ClearBeat(); _beatShakeId = who; BeatAnims(); });

            After(CaneThrow.Hold + CaneThrow.Broken + (stop == e.To ? 0.03f : 0.17f), () => { });
            return CaneThrow.Hold;
        }


        private static Pos CaneStop(BattleEvent e)
        {
            for (int i = _queueAt; i < _queue.Count && _queue[i].Type != EventType.CaneHooked; i++)
                if (_queue[i].Type == EventType.Shifted && _queue[i].UnitId == e.TargetId) return _queue[i].To;
            return e.To;
        }


        internal static void CaneSpots(int by, int who, Pos to, out Vector2 me, out Vector2 him, out bool there, out bool still)
        {
            me = CaneBody(by);
            him = CaneBody(who);
            there = PosOf(who) == to;
            still = HeadOffset(who) == Vector2.zero;
        }


        private static Vector2 CaneBody(int id)
        {
            Pos at = PosOf(id);
            RectTransform obj;
            Vector2 off = _uObj.TryGetValue(id, out obj) && obj != null && obj.gameObject.activeSelf ? obj.anchoredPosition * (48f / _cell) : Vector2.zero;
            return new Vector2(at.X * 48f + 24f + off.x, at.Y * 48f + 25f - off.y);
        }


        private static float ShatterBeat(BattleEvent e)
        {
            CaneCrumbs.Spawn(_fxLayer, CaneBody(e.TargetId) + new Vector2(Math.Sign(e.From.X - e.To.X) * 10f, Math.Sign(e.From.Y - e.To.Y) * 10f), _ox, _oy, _cell);
            return CaneCrumbs.Last;
        }


        private static string BrittleRow(MeleeOdds mo) { return mo.Breaks ? Loc.T("nightrun.battle.badge_brittle") : null; }

        private static List<string> BrittleRows(MeleeOdds mo) { return mo.Breaks ? new List<string> { BrittleRow(mo) } : null; }


        private static string BrittleRowTwo(MeleeOdds first, MeleeOdds second)
        {
            if (first.Breaks == second.Breaks) return BrittleRow(first);
            return Loc.T("nightrun.skill.badge_row_hand", HandWord(first.Breaks ? _hand : 1 - _hand), Loc.T("nightrun.battle.badge_brittle"));
        }


        internal static int DevCaneLeft { get { return _fxLayer == null ? 0 : _fxLayer.GetComponentsInChildren<CaneThrow>().Length; } }
    }
}
