using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{
    internal static partial class BattleView
    {





        private const int SkillPickPopper = 15;
        private static Action _popDone;
        internal static bool DevPopping { get { return _trapMode == SkillPickPopper; } }


        private static ActionForecast _pickSeen;
        private static BattleAction _pickAsked;
        private static int _pickEvents, _pickVersion;


        internal static bool BeginPopper(Action done)
        {
            if (!PlayScreen.Fighting) return false;
            if (RefuseWhilePlaying("nightrun.battle.busy_use", ItemKinds.Name(ItemKind.Popper))) return false;
            HeroFirst();
            CloseMenu();
            ClearPending();
            ActionQuote? no = null;
            bool any = false;
            Pos me = _b.Player.Pos;
            foreach (Pos c in new[] { new Pos(me.X, me.Y - 1), new Pos(me.X + 1, me.Y), new Pos(me.X, me.Y + 1), new Pos(me.X - 1, me.Y) })
            {
                ActionQuote q = PlayScreen.Asked.Quote(Mine(BattleAction.Popper(c)));
                if (q.Allowed) any = true;
                else if (q.ShortOfPoints) no = q;
            }
            if (!any && no.HasValue)
            {
                _hint = WhyText.Of(no.Value, BattleAction.Popper(me));
                Refresh(false);
                return false;
            }
            _trapMode = SkillPickPopper;
            _popDone = done;
            _hint = PopperPickHint();
            ProbeLog.Line("[战斗] 礼花筒选方向" + (any ? "" : "：四边都没有人"));
            Refresh(false);
            return true;
        }

        private static string PopperPickHint() { return Loc.T("nightrun.battle.popper_pick", _b.PopperAp); }


        private static void ClearPopper() { _popDone = null; _pickSeen = null; }


        private static bool PopperToward(Pos p, out Pos cell)
        {
            Pos me = _b.Player.Pos;
            int dx = p.X - me.X, dy = p.Y - me.Y;
            cell = Math.Abs(dx) >= Math.Abs(dy) ? new Pos(me.X + Math.Sign(dx), me.Y) : new Pos(me.X, me.Y + Math.Sign(dy));
            return dx != 0 || dy != 0;
        }


        private static bool PopperAimed(out Pos cell)
        {
            cell = default(Pos);
            return _trapMode == SkillPickPopper && _b != null && _hoverX >= 0 && PopperToward(new Pos(_hoverX, _hoverY), out cell);
        }

        private static ActionForecast PopperSeen(Pos cell) { return PickSeen(BattleAction.Popper(cell)); }


        private static ActionForecast PickSeen(BattleAction a)
        {
            if (_pickSeen == null || _pickAsked.Type != a.Type || _pickAsked.Cell != a.Cell || _pickAsked.TargetId != a.TargetId || _pickEvents != _b.Events.Count || _pickVersion != PlayScreen.Version)
            {
                _pickSeen = PlayScreen.Asked.Forecast(Mine(a));
                _pickAsked = a;
                _pickEvents = _b.Events.Count;
                _pickVersion = PlayScreen.Version;
            }
            return _pickSeen;
        }


        private static void PopperClick(Pos p)
        {
            Pos cell;
            if (!PopperToward(p, out cell)) { _hint = PopperPickHint(); Refresh(false); return; }
            BattleAction a = BattleAction.Popper(cell);
            ActionQuote q = PlayScreen.Asked.Quote(Mine(a));
            if (!q.Allowed)
            {
                _hint = WhyText.Of(q, a);
                Refresh(false);
                return;
            }
            Action done = _popDone;
            ClearPending();
            _hint = "";
            if (Do(a, Loc.T("nightrun.skill.why_fail")) && done != null) ProbeLog.Try("礼花筒轰完扣物品", done);
        }


        private static void PopperTint(HashSet<Pos> cells, HashSet<Pos> crash)
        {
            Pos cell;
            if (!PopperAimed(out cell)) return;
            foreach (Pos c in _b.MyPopperCells(cell)) cells.Add(c);
            PopperPlan plan = PopperSeen(cell).Popper;
            if (plan == null) return;
            foreach (PopperFly f in plan.Flies) if (f.Hurt) { cells.Add(f.From); crash.Add(f.From); }
        }


        private static void DrawPopperPreview()
        {
            Pos cell;
            if (!PopperAimed(out cell)) return;
            ActionForecast f = PopperSeen(cell);
            if (f.Popper == null) return;
            _badgeKeepMore.Clear();
            foreach (PopperFly fly in f.Popper.Flies)
            {
                if (fly.Cells == 0) continue;
                ShiftArrow(fly.From, fly.To, fly.Hurt ? Ui.Bad : Ui.Warn);
            }
            _badgeRect = null;
            DevPopperCovers = 0;
            bool first = true;
            foreach (PopperFly fly in f.Popper.Flies)
            {
                int pain = 0;
                foreach (HitForecast h in f.Hits) if (h.OnId == fly.UnitId) pain += h.Plain.Pain;
                if (pain <= 0) continue;
                _badgeLead = true;
                _badgeTight = !first;
                first = false;
                try { Badge(fly.From, Loc.T("nightrun.battle.popper_crash", pain), "", Ui.Bad); }
                finally { _badgeLead = false; _badgeTight = false; }
                DevPopperCovers += DevBadgeCoversMore;
            }
            _badgeKeepMore.Clear();
        }


        private static void ShiftArrow(Pos from, Pos to, Color col)
        {
            float inset = Mathf.Round(_cell * 0.10f);
            col.a = 0.9f;
            Vector2 a = Center(from), z = Center(to), back = (a - z).normalized * (_cell * 0.22f), side = new Vector2(-back.y, back.x);
            Ui.Line(_aimLayer, a.x, a.y, z.x, z.y, 2f, col);
            _badgeKeepMore.Add(new Rect(_ox + to.X * _cell, _oy + to.Y * _cell, _cell, _cell));
            _badgeKeepMore.Add(Rect.MinMaxRect(Mathf.Min(a.x, z.x) - 3f, Mathf.Min(a.y, z.y) - 3f, Mathf.Max(a.x, z.x) + 3f, Mathf.Max(a.y, z.y) + 3f));
            Vector2 l = z + back + side, r = z + back - side;
            Ui.Line(_aimLayer, z.x, z.y, l.x, l.y, 2f, col);
            Ui.Line(_aimLayer, z.x, z.y, r.x, r.y, 2f, col);
            Ui.Frame(_aimLayer, _ox + to.X * _cell + inset, _oy + to.Y * _cell + inset, _cell - 2f * inset, _cell - 2f * inset, 1f, col);
        }


        internal static int DevPopperCovers;







        private static bool InPopper(EventType kind, out bool first, out bool last)
        {
            first = last = true;
            int at = _queueAt - 1, j = at - 1;
            for (; j >= 0 && _queue[j].Type != EventType.PopperFired; j--)
            {
                if (_queue[j].Type == EventType.Noise) return false;
                if (_queue[j].Type == kind) first = false;
            }
            if (j < 0) return false;
            for (j = at + 1; j < _queue.Count && _queue[j].Type != EventType.Noise; j++) if (_queue[j].Type == kind) last = false;
            return true;
        }

        private const float PopperStep = 0.01f, PopperFlight = 0.30f;


        private static float PopperBeat(BattleEvent e)
        {
            _beatLungeId = e.UnitId;
            _beatLungeAt = e.To;
            PlayMine("礼花筒", "fx_flash_bang");
            MarkLoud();
            PopperPaper(e);
            return 0.10f;
        }


        private static readonly Vector2[] PaperOff =
        {
            new Vector2(-0.22f, 0.10f), new Vector2(0.26f, -0.18f), new Vector2(0.05f, 0.28f), new Vector2(-0.30f, -0.24f),
            new Vector2(0.31f, 0.20f), new Vector2(-0.08f, -0.30f), new Vector2(0.16f, 0.04f)
        };


        private static void PopperPaper(BattleEvent e)
        {
            if (_fxLayer == null) return;
            int dx = e.To.X - e.From.X, dy = e.To.Y - e.From.Y;
            var to = new List<Vector2>();
            foreach (Pos c in _b.MyPopperCells(e.To))
            {
                int ahead = (c.X - e.From.X) * dx + (c.Y - e.From.Y) * dy, side = (c.X - e.From.X) * dy - (c.Y - e.From.Y) * dx;
                if (ahead <= 0) continue;
                for (int n = side == 0 ? 4 : 2; n > 0; n--) to.Add(Center(c) + PaperOff[to.Count % PaperOff.Length] * _cell);
            }
            Confetti.Spawn(_fxLayer, Chest(e.From) + new Vector2(dx, dy) * (_cell * 0.45f), to, _cell);
        }


        private static void ClearPaper()
        {
            if (_fxLayer != null) foreach (Confetti c in _fxLayer.GetComponentsInChildren<Confetti>()) { c.gameObject.SetActive(false); UnityEngine.Object.Destroy(c.gameObject); }
        }


        internal static int DevPaperLeft { get { return _fxLayer == null ? 0 : _fxLayer.GetComponentsInChildren<Confetti>().Length; } }
    }
}
